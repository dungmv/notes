use notes_app::editor::{Batch, Operation, Style};
use notes_app::offline::Store;
use notes_app::sync::{SyncClient, SyncError};
use notes_sync::{
    AuthResponse, ChangeCredentialsPayload, DeviceInfoDto, DeviceListResponse, KeyBundleDto,
    LoginPayload, PresignDownloadResponse, PresignUploadResponse, PullSyncResponse, PulledDeltaDto,
    PushDeltaDto, PushReceiptDto, PushSyncResponse, RecoverBundleResponse, RecoverPayload,
    RegisterPayload, SaltResponse, SyncTransport, SyncTransportError,
};
use std::collections::HashMap;
use std::sync::{Arc, Mutex};
use tempfile::tempdir;
use uuid::Uuid;

#[test]
fn restore_after_first_ack_before_first_cursor() {
    let server = Arc::new(MockTransport::new());
    let dir = tempdir().unwrap();
    let mut store = Store::open(dir.path()).unwrap();
    let mut client = SyncClient::with_transport(server.clone());
    client.register(&mut store, "https://mock.local", "ack@example.com", "pass-123", "A", "windows").unwrap();
    store.create_note("inbox").unwrap();
    server.state.lock().unwrap().tamper_next_pull = true;
    assert!(client.sync_now(&mut store).is_err());
    assert_eq!(client.status(&store).unwrap().last_server_cursor, 0);
    let op = {
        let mut state = server.state.lock().unwrap();
        state.epoch = Uuid::now_v7();
        state.deltas.pop().unwrap().client_op_id
    };
    drop(store);
    let mut store = Store::open(dir.path()).unwrap();
    client.sync_now(&mut store).unwrap();
    assert_eq!(client.status(&store).unwrap().last_server_cursor, 1);
    assert_eq!(server.state.lock().unwrap().deltas[0].client_op_id, op);
}

#[test]
fn restored_generation_replays_archived_ops_before_pending_writes() {
    let server = Arc::new(MockTransport::new());
    let a = tempdir().unwrap();
    let b = tempdir().unwrap();
    let mut first = Store::open(a.path()).unwrap();
    let mut peer = Store::open(b.path()).unwrap();
    let mut writer = SyncClient::with_transport(server.clone());
    let mut reader = SyncClient::with_transport(server.clone());
    let url = "https://mock.local";
    writer.register(&mut first, url, "restore@example.com", "pass-123", "A", "windows").unwrap();
    reader.login(&mut peer, url, "restore@example.com", "pass-123", "B", "macos").unwrap();
    let id = first.create_note("inbox").unwrap();
    for i in 0..799 { first.set_pinned(&id, i % 2 == 0).unwrap(); }
    writer.sync_now(&mut first).unwrap();
    let backup = server.state.lock().unwrap().deltas.clone();
    assert_eq!(backup.len(), 800);
    let mut note = first.open_note(&id).unwrap();
    insert_text(&mut first, &mut note, "at 801".into());
    for i in 0..199 { first.set_pinned(&id, i % 2 != 0).unwrap(); }
    writer.sync_now(&mut first).unwrap();
    reader.sync_now(&mut peer).unwrap();
    assert_eq!(reader.status(&peer).unwrap().last_server_cursor, 1000);
    let mut edit = peer.open_note(&id).unwrap();
    insert_text(&mut peer, &mut edit, "offline ".into());
    {
        let mut db = server.state.lock().unwrap();
        db.deltas = backup.clone();
        db.epoch = Uuid::now_v7();
        db.tamper_next_pull = true;
    }
    assert!(reader.sync_now(&mut peer).is_err());
    assert_eq!(reader.status(&peer).unwrap().last_server_cursor, 1000);
    assert_eq!(server.state.lock().unwrap().deltas.len(), 800);
    drop(peer);
    let mut peer = Store::open(b.path()).unwrap();
    reader.sync_now(&mut peer).unwrap();
    assert_eq!(reader.status(&peer).unwrap().last_server_cursor, 1001);
    writer.sync_now(&mut first).unwrap();
    assert_eq!(first.open_note(&id).unwrap().snapshot(), edit.snapshot());
    // A replacement generation reuses all seq numbers with unrelated operations.
    for i in 0..202 { first.set_pinned(&id, i % 2 == 0).unwrap(); }
    writer.sync_now(&mut first).unwrap();
    let mut replacement = backup;
    for mut row in server.state.lock().unwrap().deltas[1001..].iter().cloned() {
        row.server_seq = replacement.len() as i64 + 1;
        replacement.push(row);
    }
    {
        let mut db = server.state.lock().unwrap();
        db.epoch = Uuid::now_v7();
        db.deltas = replacement;
    }
    reader.sync_now(&mut peer).unwrap();
    assert_eq!(server.state.lock().unwrap().deltas.len(), 1203);
    assert_eq!(reader.sync_now(&mut peer).unwrap().pulled, 0);
}

#[test]
#[ignore = "requires an isolated backend and external restore coordinator"]
fn live_restore_drill() {
    let signal = std::path::PathBuf::from(std::env::var("NOTES_DRILL_DIR").unwrap());
    let url = "http://127.0.0.1:28080";
    let wait = |step: &str| {
        std::fs::write(signal.join(step), b"ready").unwrap();
        for _ in 0..600 {
            if signal.join(format!("{step}.done")).exists() { return; }
            std::thread::sleep(std::time::Duration::from_millis(500));
        }
        panic!("coordinator timeout {step}");
    };
    let a = tempdir().unwrap();
    let b = tempdir().unwrap();
    let mut first = Store::open(a.path()).unwrap();
    let mut peer = Store::open(b.path()).unwrap();
    let mut writer = SyncClient::new();
    let mut reader = SyncClient::new();
    let email = format!("drill-{}@example.com", Uuid::now_v7());
    writer.register(&mut first, url, &email, "pass-123", "A", "windows").unwrap();
    reader.login(&mut peer, url, &email, "pass-123", "B", "windows").unwrap();
    let id = first.create_note("inbox").unwrap();
    writer.sync_now(&mut first).unwrap();
    reader.sync_now(&mut peer).unwrap();
    let mut note = first.open_note(&id).unwrap();
    insert_text(&mut first, &mut note, "before backup".into());
    let block = note.snapshot().blocks[0].id.clone();
    let rev = note.snapshot().revision;
    first.paste_image(&mut note, rev, block, 0, 0, TINY_PNG).unwrap();
    writer.sync_now(&mut first).unwrap();
    reader.sync_now(&mut peer).unwrap();
    wait("backup");
    insert_text(&mut first, &mut note, "after backup".into());
    first.set_pinned(&id, true).unwrap();
    let deleted = first.create_note("inbox").unwrap();
    first.set_deleted(&deleted, true).unwrap();
    writer.sync_now(&mut first).unwrap();
    writer.compact_acked_updates(&mut first).unwrap();
    reader.sync_now(&mut peer).unwrap();
    let expected = reader.status(&peer).unwrap().last_server_cursor;
    wait("restore");
    drop(peer);
    let mut peer = Store::open(b.path()).unwrap();
    reader.sync_now(&mut peer).unwrap();
    assert_eq!(reader.status(&peer).unwrap().last_server_cursor, expected);
    writer.sync_now(&mut first).unwrap();
    let c = tempdir().unwrap();
    let mut fresh = Store::open(c.path()).unwrap();
    let mut newcomer = SyncClient::new();
    newcomer.login(&mut fresh, url, &email, "pass-123", "C", "windows").unwrap();
    newcomer.sync_now(&mut fresh).unwrap();
    let restored = fresh.open_note(&id).unwrap();
    assert_eq!(restored.snapshot(), note.snapshot());
    assert_eq!(serde_json::to_value(fresh.note(&id).unwrap()).unwrap()["pinned"], true);
    assert_eq!(serde_json::to_value(fresh.note(&deleted).unwrap()).unwrap()["deleted"], true);
    let image = restored.snapshot().blocks.iter().find_map(|b| match &b.kind {
        notes_app::editor::BlockKind::Image { attachment_id } => Some(attachment_id),
        _ => None,
    }).unwrap();
    assert_eq!(std::fs::read(fresh.image_path(&restored, image).unwrap()).unwrap(), TINY_PNG);
    assert_eq!(newcomer.sync_now(&mut fresh).unwrap().pulled, 0);
}


#[test]
fn profile_binding_survives_logout_migration_and_late_workers() {
    let transport = Arc::new(MockTransport::new());
    let a = tempdir().unwrap();
    let b = tempdir().unwrap();
    let mut first = Store::open(a.path()).unwrap();
    let mut second = Store::open(b.path()).unwrap();
    let mut client = SyncClient::with_transport(transport.clone());
    let mut other = SyncClient::with_transport(transport.clone());
    let server = "https://mock.local/accounts";
    let email = "a@example.com";
    let id = first.create_note("inbox").unwrap();
    client.register(&mut first, server, email, "pass-123", "A", "windows").unwrap();
    client.sync_now(&mut first).unwrap();
    let mut note = first.open_note(&id).unwrap();
    insert_text(&mut first, &mut note, "private A".into());
    client.clear_session(&mut first).unwrap();
    insert_text(&mut first, &mut note, "offline ".into());
    assert!(matches!(client.login(&mut first, server, "b@example.com", "pass-123", "B", "windows"), Err(SyncError::WrongStore)));
    assert!(matches!(client.login(&mut first, "https://mock.local/other", email, "pass-123", "B", "windows"), Err(SyncError::WrongStore)));
    other.register(&mut second, server, "b@example.com", "pass-123", "B", "windows").unwrap();
    assert!(second.note(&id).is_err());
    assert_eq!(other.status(&second).unwrap().pending_outbox_count, 0);
    drop(first);
    let mut first = Store::open(a.path()).unwrap();
    client.login(&mut first, "https://MOCK.local:443/accounts/", email, "pass-123", "A", "windows").unwrap();
    assert_eq!(client.status(&first).unwrap().pending_outbox_count, 2);
    assert!(matches!(other.sync_now(&mut first), Err(SyncError::WrongStore)));
    assert_eq!(client.sync_now(&mut first).unwrap().pushed, 2);
    assert_eq!(client.sync_now(&mut first).unwrap().pushed, 0);
    let db = rusqlite::Connection::open(a.path().join("notes.sqlite3")).unwrap();
    db.execute("UPDATE sync_config SET user_id=?1", [Uuid::now_v7().to_string()]).unwrap();
    assert!(matches!(client.sync_now(&mut first), Err(SyncError::WrongStore)));
}


#[test]
fn attachment_bootstrap_and_undo_survive_outbox_cleanup() {
    let server = Arc::new(MockTransport::new());
    let a = tempdir().unwrap();
    let b = tempdir().unwrap();
    let mut store = Store::open(a.path()).unwrap();
    let id = store.create_note("inbox").unwrap();
    let mut note = store.open_note(&id).unwrap();
    let first = note.snapshot().blocks[0].id.clone();
    store.paste_image(&mut note, 0, first, 0, 0, TINY_PNG).unwrap();
    let image = note.snapshot().blocks.iter().find_map(|block| match &block.kind {
        notes_app::editor::BlockKind::Image { attachment_id } => Some(attachment_id.clone()),
        _ => None,
    }).unwrap();
    let mut writer = SyncClient::with_transport(server.clone());
    writer.register(&mut store, "https://mock.local", "image@example.com", "pass-123", "A", "windows").unwrap();
    server.state.lock().unwrap().reject_upload = true;
    assert!(writer.sync_now(&mut store).is_err());
    assert!(server.state.lock().unwrap().deltas.is_empty());
    assert_eq!(writer.status(&store).unwrap().pending_outbox_count, 2);
    writer.sync_now(&mut store).unwrap();
    let mut peer = Store::open(b.path()).unwrap();
    let mut reader = SyncClient::with_transport(server.clone());
    reader.login(&mut peer, "https://mock.local", "image@example.com", "pass-123", "B", "macos").unwrap();
    reader.sync_now(&mut peer).unwrap();
    let copy = peer.open_note(&id).unwrap();
    assert_eq!(std::fs::read(peer.image_path(&copy, &image).unwrap()).unwrap(), TINY_PNG);
    let rev = note.snapshot().revision;
    let undone = store.history(&mut note, rev, false).unwrap();
    writer.sync_now(&mut store).unwrap();
    store.history(&mut note, undone.revision, true).unwrap();
    writer.sync_now(&mut store).unwrap();
    reader.sync_now(&mut peer).unwrap();
    assert_eq!(peer.open_note(&id).unwrap().snapshot(), note.snapshot());
    assert_eq!(std::fs::read(store.image_path(&note, &image).unwrap()).unwrap(), TINY_PNG);
    let cursor = writer.status(&store).unwrap().last_server_cursor;
    let path = store.image_path(&note, &image).unwrap();
    std::fs::remove_file(&path).unwrap();
    {
        let mut state = server.state.lock().unwrap();
        state.epoch = Uuid::now_v7();
        state.blobs.clear();
    }
    assert!(writer.sync_now(&mut store).is_err());
    assert_eq!(writer.status(&store).unwrap().last_server_cursor, cursor);
    reader.sync_now(&mut peer).unwrap();
    writer.sync_now(&mut store).unwrap();
    assert_eq!(std::fs::read(path).unwrap(), TINY_PNG);
}

#[test]
fn outbox_retains_exact_retry_and_unverified_payloads() {
    retention_case(35);
}

#[test]
#[ignore = "1000 durable edits and retries"]
fn measure_outbox_retention() {
    retention_case(1000);
}

fn retention_case(count: usize) {
    let server = Arc::new(MockTransport::new());
    let dir = tempdir().unwrap();
    let mut store = Store::open(dir.path()).unwrap();
    let mut client = SyncClient::with_transport(server.clone());
    client.register(&mut store, "https://mock.local", "retain@example.com", "pass-123", "A", "windows").unwrap();
    let id = store.create_note("inbox").unwrap();
    let mut note = store.open_note(&id).unwrap();
    for _ in 0..count {
        insert_text(&mut store, &mut note, "a".into());
    }
    let db = rusqlite::Connection::open(dir.path().join("notes.sqlite3")).unwrap();
    let sizes = || db.query_row(
        "SELECT sum(length(CAST(payload_json AS BLOB))),sum(length(encrypted_payload)) FROM sync_outbox",
        [], |r| Ok((r.get::<_, i64>(0)?, r.get::<_, i64>(1)?)),
    ).unwrap();
    let pending = || db.query_row(
        "SELECT client_op_id,encrypted_payload,payload_json FROM sync_outbox WHERE acked=0 ORDER BY seq DESC LIMIT 1",
        [], |r| Ok((r.get::<_, String>(0)?, r.get::<_, Vec<u8>>(1)?, r.get::<_, String>(2)?)),
    ).unwrap();
    server.state.lock().unwrap().drop_last_receipt = true;
    assert!(client.sync_now(&mut store).is_err());
    let retry = pending();
    let before = sizes();
    assert_eq!(client.compact_acked_updates(&mut store).unwrap(), 0);
    assert_eq!(pending(), retry);
    drop(store);
    let mut store = Store::open(dir.path()).unwrap();
    // Abort the second cleanup transaction. First batch should stay committed.
    db.execute_batch("CREATE TRIGGER interrupt_cleanup BEFORE UPDATE OF payload_json ON sync_outbox
        WHEN NEW.seq > 17 BEGIN SELECT RAISE(ABORT,'interrupted'); END;").unwrap();
    client.sync_now(&mut store).unwrap();
    assert!(client.compact_acked_updates(&mut store).is_err());
    let partial = sizes();
    assert!(partial.0 < before.0 && partial.1 == before.1);
    db.execute_batch("DROP TRIGGER interrupt_cleanup;
        UPDATE sync_outbox SET payload_json=json_set(payload_json,'$.extra',1) WHERE seq=18;").unwrap();
    drop(store);
    let mut store = Store::open(dir.path()).unwrap();
    assert_eq!(client.compact_acked_updates(&mut store).unwrap(), count - 17);
    assert_eq!(client.compact_acked_updates(&mut store).unwrap(), 0);
    let after = sizes();
    eprintln!("outbox bytes (json, envelope) before={before:?} interrupted={partial:?} after={after:?}");
    assert!(after.0 < partial.0 && after.1 == before.1);
    let retained: bool = db.query_row(
        "SELECT payload_json <> '{}' FROM sync_outbox WHERE seq=18", [], |r| r.get(0),
    ).unwrap();
    assert!(retained);
    let envelope: Vec<u8> = db.query_row(
        "SELECT encrypted_payload FROM sync_outbox WHERE client_op_id=?1 AND acked=1",
        [&retry.0], |r| r.get(0),
    ).unwrap();
    assert_eq!(envelope, retry.1);
    assert_eq!(server.state.lock().unwrap().deltas.len(), count + 1);
    assert_eq!(store.open_note(&id).unwrap().snapshot(), note.snapshot());
}


#[test]
fn incremental_pages_require_their_base_and_replay_once() {
    let server = Arc::new(MockTransport::new());
    let a = tempdir().unwrap();
    let b = tempdir().unwrap();
    let mut store = Store::open(a.path()).unwrap();
    let mut peer = Store::open(b.path()).unwrap();
    let mut writer = SyncClient::with_transport(server.clone());
    let mut reader = SyncClient::with_transport(server.clone());
    writer.register(&mut store, "https://mock.local", "edits@example.com", "pass-123", "A", "windows").unwrap();
    let id = store.create_note("inbox").unwrap();
    let mut note = store.open_note(&id).unwrap();
    insert_text(&mut store, &mut note, "base".into());
    insert_text(&mut store, &mut note, "next".into());
    // Exercise the legacy reader: no base_vector_b64 field, plain yrs v1 merge.
    {
        use base64::{Engine as _, engine::general_purpose::STANDARD};
        use yrs::{Doc, ReadTxn, StateVector, Transact, Update, updates::decoder::Decode};
        #[derive(serde::Deserialize)]
        struct LegacyBody {
            crdt_state_b64: String,
        }
        let db = rusqlite::Connection::open(a.path().join("notes.sqlite3")).unwrap();
        let mut stmt = db.prepare("SELECT payload_json FROM sync_outbox WHERE entity_id=?1 ORDER BY seq").unwrap();
        let legacy = Doc::new();
        for row in stmt.query_map([&id], |r| r.get::<_, String>(0)).unwrap() {
            let payload: LegacyBody = serde_json::from_str(&row.unwrap()).unwrap();
            let bytes = STANDARD.decode(payload.crdt_state_b64).unwrap();
            legacy.transact_mut().apply_update(Update::decode_v1(&bytes).unwrap()).unwrap();
        }
        let bytes = legacy.transact().encode_state_as_update_v1(&StateVector::default());
        assert_eq!(notes_app::editor::Editor::from_state(&bytes).unwrap().snapshot(), note.snapshot());
    }
    writer.sync_now(&mut store).unwrap();
    reader.login(&mut peer, "https://mock.local", "edits@example.com", "pass-123", "B", "macos").unwrap();

    let original = server.state.lock().unwrap().deltas.clone();
    let last = original.last().unwrap();
    server.state.lock().unwrap().deltas = vec![last.clone()];
    assert!(matches!(reader.sync_now(&mut peer), Err(SyncError::InvalidData(_))));
    assert_eq!(reader.status(&peer).unwrap().last_server_cursor, 0);

    // Deliver the create and second edit without the first, then repair the page.
    let mut skipped = original.clone();
    skipped.remove(original.len() - 2);
    server.state.lock().unwrap().deltas = skipped;
    assert!(matches!(reader.sync_now(&mut peer), Err(SyncError::InvalidData(_))));
    let mut duplicate = last.clone();
    duplicate.server_seq += 1;
    let mut repaired = original;
    repaired.push(duplicate);
    server.state.lock().unwrap().deltas = repaired;
    reader.sync_now(&mut peer).unwrap();
    assert_eq!(peer.open_note(&id).unwrap().snapshot(), note.snapshot());

    // Two offline inserts at opposite ends must both survive layout conflict.
    let mut other = peer.open_note(&id).unwrap();
    insert_text(&mut store, &mut note, "A".into());
    let batch = Batch {
        revision: other.snapshot().revision,
        operations: vec![Operation::Replace {
            id: other.snapshot().blocks[0].id.clone(), cell: None,
            start: 8, end: 8, text: "B".into(),
        }],
        external: false,
    };
    peer.apply(&mut other, batch).unwrap();
    writer.sync_now(&mut store).unwrap();
    reader.sync_now(&mut peer).unwrap();
    writer.sync_now(&mut store).unwrap();
    for device in [&store, &peer] {
        assert_eq!(serde_json::to_value(device.note(&id).unwrap()).unwrap()["title"], "AnextbaseB");
    }
}


fn insert_text(store: &mut Store, note: &mut notes_app::offline::NoteEditor, text: String) {
    let batch = Batch {
        revision: note.snapshot().revision,
        operations: vec![Operation::Replace {
            id: note.snapshot().blocks[0].id.clone(),
            cell: None,
            start: 0,
            end: 0,
            text,
        }],
        external: false,
    };
    store.apply(note, batch).unwrap();
}

#[test]
#[ignore = "release benchmark with 100 durable saves"]
fn measure_sync_edits() {
    let server = Arc::new(MockTransport::new());
    let a = tempdir().unwrap();
    let b = tempdir().unwrap();
    let mut store = Store::open(a.path()).unwrap();
    let id = store.create_note("inbox").unwrap();
    let mut note = store.open_note(&id).unwrap();
    insert_text(&mut store, &mut note, "a".repeat(130_000));
    let mut client = SyncClient::with_transport(server.clone());
    client.register(&mut store, "https://mock.local", "test@example.com", "pass-123", "A", "windows").unwrap();
    client.sync_now(&mut store).unwrap();
    let bootstrap = server.state.lock().unwrap().deltas.len();
    for _ in 0..100 {
        insert_text(&mut store, &mut note, "x".into());
    }
    client.sync_now(&mut store).unwrap();
    let bytes: usize = server.state.lock().unwrap().deltas[bootstrap..].iter()
        .map(|row| row.encrypted_payload_b64.len()).sum();
    let mut peer = Store::open(b.path()).unwrap();
    let mut reader = SyncClient::with_transport(server);
    reader.login(&mut peer, "https://mock.local", "test@example.com", "pass-123", "B", "macos").unwrap();
    let start = std::time::Instant::now();
    reader.sync_now(&mut peer).unwrap();
    eprintln!("bootstrap_rows={bootstrap} b64_bytes={bytes} mean={} replay={:?}", bytes / 100, start.elapsed());
    assert_eq!(note.snapshot(), peer.open_note(&id).unwrap().snapshot());
}


#[derive(Default)]
struct ServerState {
    epoch: Uuid,
    reject_upload: bool,
    users: HashMap<String, MockUser>,
    devices: HashMap<Uuid, DeviceInfoDto>,
    deltas: Vec<PulledDeltaDto>,
    blobs: HashMap<String, Vec<u8>>,
    staging: HashMap<String, Vec<u8>>,
    tamper_next_pull: bool,
    drop_last_receipt: bool,
}

struct MockUser {
    id: Uuid,
    auth_key_b64: String,
    kdf_salt_b64: String,
    kdf_params: notes_crypto::KdfParams,
    wrapped_amk_b64: String,
    recovery_wrapped_amk_b64: Option<String>,
    recovery_auth_key_b64: Option<String>,
    key_version: u32,
}

struct MockTransport {
    state: Arc<Mutex<ServerState>>,
}

impl MockTransport {
    fn new() -> Self {
        Self {
            state: Arc::new(Mutex::new(ServerState::default())),
        }
    }

    fn require_active_device(s: &ServerState, device_id: Uuid) -> Result<(), SyncTransportError> {
        match s.devices.get(&device_id) {
            Some(d) if d.revoked_at.is_none() => Ok(()),
            _ => Err(SyncTransportError::Unauthorized),
        }
    }
}

impl SyncTransport for MockTransport {
    fn sync_status(&self, _: &str, device: Uuid) -> Result<notes_sync::ServerStatus, SyncTransportError> {
        let state = self.state.lock().unwrap();
        Self::require_active_device(&state, device)?;
        Ok(notes_sync::ServerStatus {
            sync_epoch: state.epoch,
            last_sync_seq: state.deltas.len() as i64,
        })
    }

    fn health(&self) -> Result<(), SyncTransportError> {
        Ok(())
    }

    fn get_salt(&self, email: &str) -> Result<SaltResponse, SyncTransportError> {
        let s = self.state.lock().unwrap();
        let u = s
            .users
            .get(email)
            .ok_or(SyncTransportError::Unauthorized)?;
        Ok(SaltResponse {
            kdf_salt_b64: u.kdf_salt_b64.clone(),
            kdf_params: u.kdf_params.clone(),
        })
    }

    fn register(&self, payload: &RegisterPayload) -> Result<AuthResponse, SyncTransportError> {
        let mut s = self.state.lock().unwrap();
        let user_id = Uuid::now_v7();
        s.users.insert(
            payload.email.clone(),
            MockUser {
                id: user_id,
                auth_key_b64: payload.auth_key_b64.clone(),
                kdf_salt_b64: payload.kdf_salt_b64.clone(),
                kdf_params: payload.kdf_params.clone(),
                wrapped_amk_b64: payload.wrapped_amk_b64.clone(),
                recovery_wrapped_amk_b64: payload.recovery_wrapped_amk_b64.clone(),
                recovery_auth_key_b64: payload.recovery_auth_key_b64.clone(),
                key_version: 1,
            },
        );
        s.devices.insert(
            payload.device_id,
            DeviceInfoDto {
                id: payload.device_id,
                device_name: payload.device_name.clone(),
                platform: payload.platform.clone(),
                last_seen_at: 1,
                revoked_at: None,
                created_at: 1,
                is_current: true,
            },
        );
        Ok(AuthResponse {
            user_id,
            device_id: payload.device_id,
            access_token: format!("tok-{}", payload.device_id),
            refresh_token: format!("ref-{}", payload.device_id),
            key_bundle: KeyBundleDto {
                wrapped_amk_b64: payload.wrapped_amk_b64.clone(),
                recovery_wrapped_amk_b64: payload.recovery_wrapped_amk_b64.clone(),
                key_ring_encrypted_b64: None,
                key_version: 1,
            },
        })
    }

    fn login(&self, payload: &LoginPayload) -> Result<AuthResponse, SyncTransportError> {
        let mut s = self.state.lock().unwrap();
        let u = s
            .users
            .get(&payload.email)
            .ok_or(SyncTransportError::Unauthorized)?;
        if u.auth_key_b64 != payload.auth_key_b64 {
            return Err(SyncTransportError::Unauthorized);
        }
        let user_id = u.id;
        let bundle = KeyBundleDto {
            wrapped_amk_b64: u.wrapped_amk_b64.clone(),
            recovery_wrapped_amk_b64: u.recovery_wrapped_amk_b64.clone(),
            key_ring_encrypted_b64: None,
            key_version: u.key_version,
        };
        s.devices.insert(
            payload.device_id,
            DeviceInfoDto {
                id: payload.device_id,
                device_name: payload.device_name.clone(),
                platform: payload.platform.clone(),
                last_seen_at: 3,
                revoked_at: None,
                created_at: 3,
                is_current: true,
            },
        );
        s.devices.insert(
            payload.device_id,
            DeviceInfoDto {
                id: payload.device_id,
                device_name: payload.device_name.clone(),
                platform: payload.platform.clone(),
                last_seen_at: 2,
                revoked_at: None,
                created_at: 2,
                is_current: true,
            },
        );
        Ok(AuthResponse {
            user_id,
            device_id: payload.device_id,
            access_token: format!("tok-{}", payload.device_id),
            refresh_token: format!("ref-{}", payload.device_id),
            key_bundle: bundle,
        })
    }

    fn refresh(&self, _refresh_token: &str, device_id: Uuid) -> Result<AuthResponse, SyncTransportError> {
        let s = self.state.lock().unwrap();
        Self::require_active_device(&s, device_id)?;
        let u = s.users.values().next().unwrap();
        Ok(AuthResponse {
            user_id: u.id,
            device_id,
            access_token: format!("tok-{device_id}"),
            refresh_token: format!("ref2-{device_id}"),
            key_bundle: KeyBundleDto {
                wrapped_amk_b64: u.wrapped_amk_b64.clone(),
                recovery_wrapped_amk_b64: u.recovery_wrapped_amk_b64.clone(),
                key_ring_encrypted_b64: None,
                key_version: u.key_version,
            },
        })
    }

    fn change_credentials(
        &self,
        _access_token: &str,
        device_id: Uuid,
        payload: &ChangeCredentialsPayload,
    ) -> Result<(), SyncTransportError> {
        let mut s = self.state.lock().unwrap();
        Self::require_active_device(&s, device_id)?;
        let u = s.users.values_mut().next().unwrap();
        if u.auth_key_b64 != payload.current_auth_key_b64 {
            return Err(SyncTransportError::Unauthorized);
        }
        u.auth_key_b64 = payload.new_auth_key_b64.clone();
        u.kdf_salt_b64 = payload.new_kdf_salt_b64.clone();
        u.kdf_params = payload.new_kdf_params.clone();
        u.wrapped_amk_b64 = payload.new_wrapped_amk_b64.clone();
        Ok(())
    }

    fn recover_bundle(
        &self,
        email: &str,
        recovery_auth_key_b64: &str,
    ) -> Result<RecoverBundleResponse, SyncTransportError> {
        let s = self.state.lock().unwrap();
        let u = s
            .users
            .get(email)
            .ok_or(SyncTransportError::Unauthorized)?;
        if u.recovery_auth_key_b64.as_deref() != Some(recovery_auth_key_b64) {
            return Err(SyncTransportError::Unauthorized);
        }
        Ok(RecoverBundleResponse {
            user_id: u.id,
            recovery_wrapped_amk_b64: u.recovery_wrapped_amk_b64.clone().unwrap(),
            key_version: u.key_version,
        })
    }

    fn recover(&self, payload: &RecoverPayload) -> Result<AuthResponse, SyncTransportError> {
        let mut s = self.state.lock().unwrap();
        let u = s
            .users
            .get_mut(&payload.email)
            .ok_or(SyncTransportError::Unauthorized)?;
        if u.recovery_auth_key_b64.as_deref() != Some(&payload.recovery_auth_key_b64) {
            return Err(SyncTransportError::Unauthorized);
        }
        u.auth_key_b64 = payload.new_auth_key_b64.clone();
        u.kdf_salt_b64 = payload.new_kdf_salt_b64.clone();
        u.kdf_params = payload.new_kdf_params.clone();
        u.wrapped_amk_b64 = payload.new_wrapped_amk_b64.clone();
        let user_id = u.id;
        let bundle = KeyBundleDto {
            wrapped_amk_b64: u.wrapped_amk_b64.clone(),
            recovery_wrapped_amk_b64: u.recovery_wrapped_amk_b64.clone(),
            key_ring_encrypted_b64: None,
            key_version: u.key_version,
        };
        s.devices.insert(
            payload.device_id,
            DeviceInfoDto {
                id: payload.device_id,
                device_name: payload.device_name.clone(),
                platform: payload.platform.clone(),
                last_seen_at: 3,
                revoked_at: None,
                created_at: 3,
                is_current: true,
            },
        );
        Ok(AuthResponse {
            user_id,
            device_id: payload.device_id,
            access_token: format!("tok-{}", payload.device_id),
            refresh_token: format!("ref-{}", payload.device_id),
            key_bundle: bundle,
        })
    }

    fn list_devices(&self, _access_token: &str, device_id: Uuid) -> Result<DeviceListResponse, SyncTransportError> {
        let s = self.state.lock().unwrap();
        Self::require_active_device(&s, device_id)?;
        Ok(DeviceListResponse {
            devices: s.devices.values().cloned().collect(),
        })
    }

    fn revoke_device(
        &self,
        _access_token: &str,
        device_id: Uuid,
        target_device_id: Uuid,
    ) -> Result<(), SyncTransportError> {
        let mut s = self.state.lock().unwrap();
        Self::require_active_device(&s, device_id)?;
        if let Some(d) = s.devices.get_mut(&target_device_id) {
            d.revoked_at = Some(999);
        }
        Ok(())
    }

    fn push(
        &self,
        _access_token: &str,
        device_id: Uuid,
        deltas: &[PushDeltaDto],
    ) -> Result<PushSyncResponse, SyncTransportError> {
        let mut s = self.state.lock().unwrap();
        Self::require_active_device(&s, device_id)?;
        let mut receipts = Vec::new();
        for d in deltas {
            if let Some(existing) = s.deltas.iter().find(|x| x.client_op_id == d.client_op_id) {
                receipts.push(PushReceiptDto {
                    client_op_id: d.client_op_id,
                    server_seq: existing.server_seq,
                });
            } else {
                let seq = (s.deltas.len() + 1) as i64;
                s.deltas.push(PulledDeltaDto {
                    server_seq: seq,
                    device_id,
                    entity_type: d.entity_type.clone(),
                    entity_id: d.entity_id,
                    client_op_id: d.client_op_id,
                    crypto_version: d.crypto_version,
                    key_version: d.key_version,
                    encrypted_payload_b64: d.encrypted_payload_b64.clone(),
                    created_at: 1000,
                });
                receipts.push(PushReceiptDto {
                    client_op_id: d.client_op_id,
                    server_seq: seq,
                });
            }
        }
        if s.drop_last_receipt && deltas.len() < 100 {
            s.drop_last_receipt = false;
            return Err(SyncTransportError::Network("lost ACK".into()));
        }
        Ok(PushSyncResponse { receipts })
    }

    fn pull(
        &self,
        _access_token: &str,
        device_id: Uuid,
        since_seq: i64,
        _limit: u32,
    ) -> Result<PullSyncResponse, SyncTransportError> {
        let mut s = self.state.lock().unwrap();
        Self::require_active_device(&s, device_id)?;
        let mut items: Vec<PulledDeltaDto> = s
            .deltas
            .iter()
            .filter(|d| d.server_seq > since_seq)
            .take(2)
            .cloned()
            .collect();
        if s.tamper_next_pull && !items.is_empty() {
            s.tamper_next_pull = false;
            items[0].entity_id = Uuid::now_v7();
        }
        let next_cursor = items.last().map(|d| d.server_seq).unwrap_or(since_seq);
        let has_more = s.deltas.iter().any(|d| d.server_seq > next_cursor);
        Ok(PullSyncResponse {
            deltas: items,
            next_cursor,
            has_more,
        })
    }

    fn presign_upload(
        &self,
        _access_token: &str,
        device_id: Uuid,
        content_hash: &str,
        _byte_size: u64,
        _ciphertext_sha256: &str,
    ) -> Result<PresignUploadResponse, SyncTransportError> {
        let s = self.state.lock().unwrap();
        Self::require_active_device(&s, device_id)?;
        if s.blobs.contains_key(content_hash) {
            return Ok(PresignUploadResponse {
                exists: true,
                upload_url: None,
                upload_token: None,
            });
        }
        Ok(PresignUploadResponse {
            exists: false,
            upload_url: Some(format!("mock://upload/{content_hash}")),
            upload_token: Some(content_hash.to_string()),
        })
    }

    fn upload_presigned(&self, upload_url: &str, bytes: &[u8]) -> Result<(), SyncTransportError> {
        let key = upload_url.trim_start_matches("mock://upload/").to_string();
        self.state.lock().unwrap().staging.insert(key, bytes.to_vec());
        Ok(())
    }

    fn complete_upload(
        &self,
        _access_token: &str,
        device_id: Uuid,
        upload_token: &str,
    ) -> Result<(), SyncTransportError> {
        let mut s = self.state.lock().unwrap();
        Self::require_active_device(&s, device_id)?;
        let bytes = s.staging.remove(upload_token).unwrap();
        if std::mem::take(&mut s.reject_upload) {
            return Err(SyncTransportError::Http {
                status: 422,
                message: "blob_checksum_mismatch".into(),
            });
        }
        s.blobs.insert(upload_token.to_string(), bytes);
        Ok(())
    }

    fn presign_download(
        &self,
        _access_token: &str,
        device_id: Uuid,
        content_hash: &str,
    ) -> Result<PresignDownloadResponse, SyncTransportError> {
        let s = self.state.lock().unwrap();
        Self::require_active_device(&s, device_id)?;
        if !s.blobs.contains_key(content_hash) {
            return Err(SyncTransportError::Http {
                status: 404,
                message: "not found".into(),
            });
        }
        Ok(PresignDownloadResponse {
            download_url: format!("mock://download/{content_hash}"),
        })
    }

    fn download_presigned(&self, download_url: &str) -> Result<Vec<u8>, SyncTransportError> {
        let key = download_url.trim_start_matches("mock://download/");
        Ok(self.state.lock().unwrap().blobs.get(key).unwrap().clone())
    }
}

const TINY_PNG: &[u8] = b"\x89PNG\r\n\x1a\n\x00\x00\x00\rIHDR\x00\x00\x00\x01\x00\x00\x00\x01\x08\x06\x00\x00\x00\x1f\x15c4";

#[test]
fn folder_deletion_converges_with_offline_writes_and_v7_replay() {
    let server = Arc::new(MockTransport::new());
    let a = tempdir().unwrap();
    let b = tempdir().unwrap();
    let mut first = Store::open(a.path()).unwrap();
    let mut second = Store::open(b.path()).unwrap();
    let root = first.create_folder("Parent", None).unwrap();
    let removed = first.create_folder("Removed", Some(&root)).unwrap();
    let child = first.create_folder("Existing child", Some(&removed)).unwrap();
    let other = first.create_folder("Other", None).unwrap();
    let edited = first.create_note(&removed).unwrap();
    let moved = first.create_note(&removed).unwrap();
    let smart = first.create_smart_folder("Device filter", r#"{"tag":"test"}"#).unwrap();
    let mut one = SyncClient::with_transport(server.clone());
    let mut two = SyncClient::with_transport(server);
    one.register(&mut first, "https://mock.local", "folders@example.com", "fixture-pass",
        "A", "windows").unwrap();
    one.sync_now(&mut first).unwrap();
    two.login(&mut second, "https://mock.local", "folders@example.com", "fixture-pass",
        "B", "windows").unwrap();
    two.sync_now(&mut second).unwrap();
    assert!(!second.folders().unwrap().iter().any(|folder| folder.id == smart));
    assert_eq!(second.folders().unwrap().iter().find(|folder| folder.id == child).unwrap().parent_id.as_deref(),
        Some(removed.as_str()));

    first.delete_folder(&removed).unwrap();
    one.sync_now(&mut first).unwrap();
    second.rename_folder(&removed, "Offline rename").unwrap();
    let late_child = second.create_folder("Offline child", Some(&removed)).unwrap();
    let late_note = second.create_note(&removed).unwrap();
    second.move_note(&moved, &other).unwrap();
    let mut editor = second.open_note(&edited).unwrap();
    let block = editor.snapshot().blocks[0].id.clone();
    let revision = editor.snapshot().revision;
    second.apply(&mut editor, Batch {
        revision,
        operations: vec![Operation::Replace {
            id: block, cell: None, start: 0, end: 0, text: "Offline edit".to_owned(),
        }],
        external: false,
    }).unwrap();
    let result = two.sync_now(&mut second).unwrap();
    assert!(result.folders_changed && result.notes_list_changed);
    assert!(result.changed_note_ids.contains(&edited));
    one.sync_now(&mut first).unwrap();
    assert_eq!(one.sync_now(&mut first).unwrap().pushed, 0);

    let assert_converged = |store: &Store| {
        let folders = store.folders().unwrap();
        assert!(!folders.iter().any(|folder| folder.id == removed));
        for id in [&child, &late_child] {
            assert_eq!(folders.iter().find(|folder| &folder.id == id).unwrap().parent_id.as_deref(),
                Some(root.as_str()));
        }
        for id in [&edited, &late_note] {
            assert_eq!(serde_json::to_value(store.note(id).unwrap()).unwrap()["folder_id"], "inbox");
        }
        assert_eq!(serde_json::to_value(store.note(&moved).unwrap()).unwrap()["folder_id"], other);
        assert_eq!(store.note(&edited).unwrap().title(), "Offline edit");
    };
    assert_converged(&first);
    assert_converged(&second);

    // v7 readers recognize the operation and ignore the new fields.
    #[derive(serde::Deserialize)]
    #[serde(tag = "op", rename_all = "snake_case")]
    enum LegacyFolderOps {
        FolderUpsert { id: String, name: String },
        NoteMove { id: String, folder_id: String },
    }
    let connection = rusqlite::Connection::open(a.path().join("notes.sqlite3")).unwrap();
    let tombstone: String = connection.query_row(
        "SELECT payload_json FROM sync_outbox WHERE entity_id=?1 AND json_extract(payload_json,'$.deleted_at') IS NOT NULL",
        [&removed], |row| row.get(0),
    ).unwrap();
    assert!(matches!(serde_json::from_str::<LegacyFolderOps>(&tombstone).unwrap(),
        LegacyFolderOps::FolderUpsert { id, name } if id == removed && name == "Removed"));
    let move_payload: String = connection.query_row(
        "SELECT payload_json FROM sync_outbox WHERE entity_id=?1 AND json_extract(payload_json,'$.deleted_folder_id')=?2",
        (&edited, &removed), |row| row.get(0),
    ).unwrap();
    assert!(matches!(serde_json::from_str::<LegacyFolderOps>(&move_payload).unwrap(),
        LegacyFolderOps::NoteMove { id, folder_id } if id == edited && folder_id == "inbox"));

    // Simulate a v7 store with its cursor past the new fields.
    let cursor = two.status(&second).unwrap().last_server_cursor;
    drop(second);
    let legacy = rusqlite::Connection::open(b.path().join("notes.sqlite3")).unwrap();
    legacy.execute("UPDATE folders SET deleted_at=NULL WHERE id=?1", [&removed]).unwrap();
    legacy.execute("UPDATE folders SET parent_id=NULL WHERE id=?1 OR id=?2", (&child, &late_child)).unwrap();
    legacy.execute("UPDATE notes SET folder_id=?1 WHERE id=?2", (&removed, &late_note)).unwrap();
    legacy.execute_batch("ALTER TABLE sync_config DROP COLUMN folder_replay_until; PRAGMA user_version=7;").unwrap();
    drop(legacy);
    let mut upgraded = Store::open(b.path()).unwrap();
    assert_eq!(two.status(&upgraded).unwrap().last_server_cursor, 0);
    assert_eq!(two.sync_now(&mut upgraded).unwrap().status.last_server_cursor, cursor);
    assert_converged(&upgraded);
    assert!(two.sync_now(&mut upgraded).unwrap().empty_pull);
}

#[test]
fn two_devices_converge_with_offline_edits_blobs_and_recovery() {
    let transport = Arc::new(MockTransport::new());
    let dir_a = tempdir().unwrap();
    let dir_b = tempdir().unwrap();

    let mut store_a = Store::open(dir_a.path()).unwrap();
    let mut store_b = Store::open(dir_b.path()).unwrap();

    // Device A creates offline note & folder before enabling sync
    let folder_id = store_a.create_folder("Dự án M3", None).unwrap();
    let note_id = store_a.create_note(&folder_id).unwrap();
    let mut ed_a = store_a.open_note(&note_id).unwrap();
    let blk_id = ed_a.snapshot().blocks[0].id.clone();
    store_a
        .apply(
            &mut ed_a,
            Batch {
                revision: 0,
                operations: vec![Operation::Replace {
                    id: blk_id.clone(),
                    cell: None,
                    start: 0,
                    end: 0,
                    text: "Ghi chú ban đầu".to_string(),
                }],
                external: false,
            },
        )
        .unwrap();

    // Register on A -> bootstraps offline note into outbox
    let mut sync_a = SyncClient::with_transport(transport.clone());
    let reg = sync_a
        .register(
            &mut store_a,
            "https://mock.local",
            "user@example.com",
            "pass-123",
            "Win11-A",
            "windows",
        )
        .unwrap();
    let recovery_key = reg.recovery_key.unwrap();
    let res_a = sync_a.sync_now(&mut store_a).unwrap();
    assert_eq!(res_a.pushed, 2); // folder and a single snapshot

    // Login on B and pull
    let mut sync_b = SyncClient::with_transport(transport.clone());
    sync_b
        .login(
            &mut store_b,
            "https://mock.local",
            "user@example.com",
            "pass-123",
            "macOS-B",
            "macos",
        )
        .unwrap();
    let res_b = sync_b.sync_now(&mut store_b).unwrap();
    assert_eq!(res_b.pulled, 2);
    assert_eq!(
        serde_json::to_value(store_b.note(&note_id).unwrap()).unwrap()["title"],
        "Ghi chú ban đầu"
    );

    // Both A and B edit offline concurrently (independent edits + image on A)
    let mut ed_a = store_a.open_note(&note_id).unwrap();
    let rev_a = ed_a.snapshot().revision;
    let upd_a = store_a
        .apply(
            &mut ed_a,
            Batch {
                revision: rev_a,
                operations: vec![Operation::SplitParagraph {
                    id: blk_id.clone(),
                    offset: "Ghi chú ban đầu".encode_utf16().count() as u32,
                    new_id: "blk-a".to_string(),
                }],
                external: false,
            },
        )
        .unwrap();
    let upd_a = store_a
        .apply(
            &mut ed_a,
            Batch {
                revision: upd_a.revision,
                operations: vec![Operation::Replace {
                    id: "blk-a".to_string(),
                    cell: None,
                    start: 0,
                    end: 0,
                    text: "Phần từ Windows".to_string(),
                }],
                external: false,
            },
        )
        .unwrap();
    store_a
        .paste_image(&mut ed_a, upd_a.revision, "blk-a".to_string(), 0, 0, TINY_PNG)
        .unwrap();

    let mut ed_b = store_b.open_note(&note_id).unwrap();
    let rev_b = ed_b.snapshot().revision;
    store_b
        .apply(
            &mut ed_b,
            Batch {
                revision: rev_b,
                operations: vec![Operation::Format {
                    id: blk_id.clone(),
                    cell: None,
                    start: 0,
                    end: 7,
                    style: Style::Bold,
                }],
                external: false,
            },
        )
        .unwrap();

    // Sync A -> Sync B -> Sync A
    sync_a.sync_now(&mut store_a).unwrap();
    sync_b.sync_now(&mut store_b).unwrap();
    sync_a.sync_now(&mut store_a).unwrap();

    let snap_a = store_a.open_note(&note_id).unwrap().snapshot().clone();
    let snap_b = store_b.open_note(&note_id).unwrap().snapshot().clone();
    assert_eq!(snap_a.blocks, snap_b.blocks);

    // Tampered pull fails without advancing cursor
    let cursor_before = sync_b.status(&store_b).unwrap().last_server_cursor;
    let mut ed_a = store_a.open_note(&note_id).unwrap();
    let rev_a = ed_a.snapshot().revision;
    store_a
        .apply(
            &mut ed_a,
            Batch {
                revision: rev_a,
                operations: vec![Operation::Replace {
                    id: blk_id.clone(),
                    cell: None,
                    start: 0,
                    end: 0,
                    text: "X ".to_string(),
                }],
                external: false,
            },
        )
        .unwrap();
    sync_a.sync_now(&mut store_a).unwrap();
    transport.state.lock().unwrap().tamper_next_pull = true;
    assert!(sync_b.sync_now(&mut store_b).is_err());
    assert_eq!(
        sync_b.status(&store_b).unwrap().last_server_cursor,
        cursor_before
    );
    // Clean retry succeeds
    sync_b.sync_now(&mut store_b).unwrap();

    // Password change & Recovery Key flow
    sync_a
        .change_password(&store_a, "pass-123", "pass-456")
        .unwrap();
    let mut sync_c = SyncClient::with_transport(transport.clone());
    let dir_c = tempdir().unwrap();
    let mut store_c = Store::open(dir_c.path()).unwrap();
    sync_c
        .recover_account(
            &mut store_c,
            "https://mock.local",
            "user@example.com",
            &recovery_key,
            "pass-789",
            "Win11-C",
            "windows",
        )
        .unwrap();
    sync_c.sync_now(&mut store_c).unwrap();
    assert_eq!(
        store_c.open_note(&note_id).unwrap().snapshot().blocks,
        store_a.open_note(&note_id).unwrap().snapshot().blocks
    );

    // Revoke device B
    let dev_b_id = uuid::Uuid::parse_str(&sync_b.status(&store_b).unwrap().device_id).unwrap();
    sync_a.revoke_device(&store_a, dev_b_id).unwrap();
    assert!(matches!(
        sync_b.sync_now(&mut store_b),
        Err(SyncError::Transport(notes_sync::SyncTransportError::Unauthorized))
    ));
}

#[test]
#[ignore = "requires live backend on NOTES_LIVE_SERVER"]
fn live_backend_two_device_e2ee_sync_with_blobs_and_recovery() {
    let base_url = std::env::var("NOTES_LIVE_SERVER")
        .unwrap_or_else(|_| "http://localhost:8080".to_string());
    let email = format!("live-{}@example.com", Uuid::now_v7());

    let dir_a = tempdir().unwrap();
    let dir_b = tempdir().unwrap();
    let dir_c = tempdir().unwrap();

    let mut store_a = Store::open(dir_a.path()).unwrap();
    let mut store_b = Store::open(dir_b.path()).unwrap();
    let mut store_c = Store::open(dir_c.path()).unwrap();

    let folder_id = store_a.create_folder("Live Sync M3", None).unwrap();
    let note_id = store_a.create_note(&folder_id).unwrap();
    let mut ed_a = store_a.open_note(&note_id).unwrap();
    let blk_id = ed_a.snapshot().blocks[0].id.clone();
    let u1 = store_a
        .apply(
            &mut ed_a,
            Batch {
                revision: 0,
                operations: vec![Operation::Replace {
                    id: blk_id.clone(),
                    cell: None,
                    start: 0,
                    end: 0,
                    text: "Nội dung E2EE thật".to_string(),
                }],
                external: false,
            },
        )
        .unwrap();
    store_a
        .paste_image(&mut ed_a, u1.revision, blk_id.clone(), 0, 0, TINY_PNG)
        .unwrap();

    let mut sync_a = SyncClient::new();
    let reg = sync_a
        .register(
            &mut store_a,
            &base_url,
            &email,
            "live-pass-1",
            "Win11-Live-A",
            "windows",
        )
        .unwrap();
    let recovery_key = reg.recovery_key.unwrap();
    let res_a = sync_a.sync_now(&mut store_a).unwrap();
    assert!(res_a.pushed >= 2);

    let mut sync_b = SyncClient::new();
    sync_b
        .login(
            &mut store_b,
            &base_url,
            &email,
            "live-pass-1",
            "Win11-Live-B",
            "windows",
        )
        .unwrap();
    let res_b = sync_b.sync_now(&mut store_b).unwrap();
    assert!(res_b.pulled >= 2);
    assert_eq!(
        store_b.open_note(&note_id).unwrap().snapshot().blocks,
        store_a.open_note(&note_id).unwrap().snapshot().blocks
    );

    // Concurrent edits on A & B
    let mut ed_a = store_a.open_note(&note_id).unwrap();
    let rev_a = ed_a.snapshot().revision;
    store_a
        .apply(
            &mut ed_a,
            Batch {
                revision: rev_a,
                operations: vec![Operation::Replace {
                    id: blk_id.clone(),
                    cell: None,
                    start: 0,
                    end: 0,
                    text: "[A] ".to_string(),
                }],
                external: false,
            },
        )
        .unwrap();

    let mut ed_b = store_b.open_note(&note_id).unwrap();
    let rev_b = ed_b.snapshot().revision;
    let text_blk_id = ed_b
        .snapshot()
        .blocks
        .iter()
        .find_map(|b| match &b.kind {
            notes_app::editor::BlockKind::Paragraph { content }
            | notes_app::editor::BlockKind::Styled { content, .. }
                if !content.text.is_empty() =>
            {
                Some(b.id.clone())
            }
            _ => None,
        })
        .unwrap();
    store_b
        .apply(
            &mut ed_b,
            Batch {
                revision: rev_b,
                operations: vec![Operation::Format {
                    id: text_blk_id,
                    cell: None,
                    start: 0,
                    end: 3,
                    style: Style::Bold,
                }],
                external: false,
            },
        )
        .unwrap();

    sync_a.sync_now(&mut store_a).unwrap();
    sync_b.sync_now(&mut store_b).unwrap();
    sync_a.sync_now(&mut store_a).unwrap();
    assert_eq!(
        store_a.open_note(&note_id).unwrap().snapshot().blocks,
        store_b.open_note(&note_id).unwrap().snapshot().blocks
    );

    // Password change + Recovery + Revoke B on real Spring Boot backend
    sync_a
        .change_password(&store_a, "live-pass-1", "live-pass-2")
        .unwrap();
    let mut sync_c = SyncClient::new();
    sync_c
        .recover_account(
            &mut store_c,
            &base_url,
            &email,
            &recovery_key,
            "live-pass-3",
            "Win11-Live-C",
            "windows",
        )
        .unwrap();
    sync_c.sync_now(&mut store_c).unwrap();
    assert_eq!(
        store_c.open_note(&note_id).unwrap().snapshot().blocks,
        store_a.open_note(&note_id).unwrap().snapshot().blocks
    );

    let dev_b_id = uuid::Uuid::parse_str(&sync_b.status(&store_b).unwrap().device_id).unwrap();
    sync_a.revoke_device(&store_a, dev_b_id).unwrap();
    assert!(matches!(
        sync_b.sync_now(&mut store_b),
        Err(SyncError::Transport(notes_sync::SyncTransportError::Unauthorized))
    ));
}
