use notes_crypto::KdfParams;
use serde::{Deserialize, Serialize};
use std::io::Read;
use std::time::Duration;
use uuid::Uuid;

#[derive(Debug, thiserror::Error)]
pub enum SyncTransportError {
    #[error("Mất kết nối mạng hoặc máy chủ không phản hồi: {0}")]
    Network(String),
    #[error("Phiên đăng nhập hết hạn hoặc thiết bị đã bị thu hồi")]
    Unauthorized,
    #[error("Xung đột dữ liệu đồng bộ: {0}")]
    Conflict(String),
    #[error("Lỗi máy chủ ({status}): {message}")]
    Http { status: u16, message: String },
    #[error("Dữ liệu phản hồi không hợp lệ: {0}")]
    InvalidResponse(String),
}

#[derive(Clone, Debug, Serialize, Deserialize)]
pub struct SaltResponse {
    pub kdf_salt_b64: String,
    pub kdf_params: KdfParams,
}

#[derive(Clone, Debug, Serialize, Deserialize)]
pub struct KeyBundleDto {
    pub wrapped_amk_b64: String,
    pub recovery_wrapped_amk_b64: Option<String>,
    pub key_ring_encrypted_b64: Option<String>,
    pub key_version: u32,
}

#[derive(Clone, Debug, Serialize, Deserialize)]
pub struct AuthResponse {
    pub user_id: Uuid,
    pub device_id: Uuid,
    pub access_token: String,
    pub refresh_token: String,
    pub key_bundle: KeyBundleDto,
}

#[derive(Clone, Debug, Serialize, Deserialize)]
pub struct RecoverBundleResponse {
    pub user_id: Uuid,
    pub recovery_wrapped_amk_b64: String,
    pub key_version: u32,
}

#[derive(Clone, Debug, Serialize, Deserialize)]
pub struct DeviceInfoDto {
    pub id: Uuid,
    pub device_name: String,
    pub platform: String,
    pub last_seen_at: i64,
    pub revoked_at: Option<i64>,
    pub created_at: i64,
    pub is_current: bool,
}

#[derive(Clone, Debug, Serialize, Deserialize)]
pub struct DeviceListResponse {
    pub devices: Vec<DeviceInfoDto>,
}

#[derive(Clone, Debug, Serialize, Deserialize)]
pub struct PushDeltaDto {
    pub client_op_id: Uuid,
    pub entity_type: String,
    pub entity_id: Uuid,
    pub crypto_version: u8,
    pub key_version: u32,
    pub encrypted_payload_b64: String,
}

#[derive(Clone, Debug, Serialize, Deserialize)]
pub struct PushReceiptDto {
    pub client_op_id: Uuid,
    pub server_seq: i64,
}

#[derive(Clone, Debug, Serialize, Deserialize)]
pub struct PushSyncResponse {
    pub receipts: Vec<PushReceiptDto>,
}

#[derive(Clone, Debug, Serialize, Deserialize)]
pub struct PulledDeltaDto {
    pub server_seq: i64,
    pub device_id: Uuid,
    pub entity_type: String,
    pub entity_id: Uuid,
    pub client_op_id: Uuid,
    pub crypto_version: u8,
    pub key_version: u32,
    pub encrypted_payload_b64: String,
    pub created_at: i64,
}

impl From<PulledDeltaDto> for PushDeltaDto {
    fn from(row: PulledDeltaDto) -> Self {
        Self {
            client_op_id: row.client_op_id,
            entity_type: row.entity_type,
            entity_id: row.entity_id,
            crypto_version: row.crypto_version,
            key_version: row.key_version,
            encrypted_payload_b64: row.encrypted_payload_b64,
        }
    }
}

#[derive(Clone, Debug, Serialize, Deserialize)]
pub struct PullSyncResponse {
    pub deltas: Vec<PulledDeltaDto>,
    pub next_cursor: i64,
    pub has_more: bool,
}

#[derive(Clone, Debug, Serialize, Deserialize)]
pub struct PresignUploadResponse {
    pub exists: bool,
    pub upload_url: Option<String>,
    pub upload_token: Option<String>,
}

#[derive(Clone, Debug, Serialize, Deserialize)]
pub struct PresignDownloadResponse {
    pub download_url: String,
}

#[derive(Clone, Debug, Serialize, Deserialize)]
pub struct RegisterPayload {
    pub email: String,
    pub auth_key_b64: String,
    pub kdf_salt_b64: String,
    pub kdf_params: KdfParams,
    pub wrapped_amk_b64: String,
    pub recovery_wrapped_amk_b64: Option<String>,
    pub recovery_auth_key_b64: Option<String>,
    pub device_id: Uuid,
    pub device_name: String,
    pub platform: String,
}

#[derive(Clone, Debug, Serialize, Deserialize)]
pub struct LoginPayload {
    pub email: String,
    pub auth_key_b64: String,
    pub device_id: Uuid,
    pub device_name: String,
    pub platform: String,
}

#[derive(Clone, Debug, Serialize, Deserialize)]
pub struct ChangeCredentialsPayload {
    pub current_auth_key_b64: String,
    pub new_auth_key_b64: String,
    pub new_kdf_salt_b64: String,
    pub new_kdf_params: KdfParams,
    pub new_wrapped_amk_b64: String,
}

#[derive(Clone, Debug, Serialize, Deserialize)]
pub struct RecoverPayload {
    pub email: String,
    pub recovery_auth_key_b64: String,
    pub new_auth_key_b64: String,
    pub new_kdf_salt_b64: String,
    pub new_kdf_params: KdfParams,
    pub new_wrapped_amk_b64: String,
    pub device_id: Uuid,
    pub device_name: String,
    pub platform: String,
}

#[derive(Debug, Deserialize)]
pub struct ServerStatus {
    pub sync_epoch: Uuid,
    pub last_sync_seq: i64,
}

pub trait SyncTransport: Send + Sync {
    fn sync_status(&self, token: &str, device: Uuid) -> Result<ServerStatus, SyncTransportError>;
    fn health(&self) -> Result<(), SyncTransportError>;
    fn get_salt(&self, email: &str) -> Result<SaltResponse, SyncTransportError>;
    fn register(&self, payload: &RegisterPayload) -> Result<AuthResponse, SyncTransportError>;
    fn login(&self, payload: &LoginPayload) -> Result<AuthResponse, SyncTransportError>;
    fn refresh(&self, refresh_token: &str, device_id: Uuid) -> Result<AuthResponse, SyncTransportError>;
    fn change_credentials(
        &self,
        access_token: &str,
        device_id: Uuid,
        payload: &ChangeCredentialsPayload,
    ) -> Result<(), SyncTransportError>;
    fn recover_bundle(
        &self,
        email: &str,
        recovery_auth_key_b64: &str,
    ) -> Result<RecoverBundleResponse, SyncTransportError>;
    fn recover(&self, payload: &RecoverPayload) -> Result<AuthResponse, SyncTransportError>;
    fn list_devices(&self, access_token: &str, device_id: Uuid) -> Result<DeviceListResponse, SyncTransportError>;
    fn revoke_device(
        &self,
        access_token: &str,
        device_id: Uuid,
        target_device_id: Uuid,
    ) -> Result<(), SyncTransportError>;
    fn push(
        &self,
        access_token: &str,
        device_id: Uuid,
        deltas: &[PushDeltaDto],
    ) -> Result<PushSyncResponse, SyncTransportError>;
    fn pull(
        &self,
        access_token: &str,
        device_id: Uuid,
        since_seq: i64,
        limit: u32,
    ) -> Result<PullSyncResponse, SyncTransportError>;
    fn presign_upload(
        &self,
        access_token: &str,
        device_id: Uuid,
        content_hash: &str,
        byte_size: u64,
        ciphertext_sha256: &str,
    ) -> Result<PresignUploadResponse, SyncTransportError>;
    fn upload_presigned(&self, upload_url: &str, bytes: &[u8]) -> Result<(), SyncTransportError>;
    fn complete_upload(
        &self,
        access_token: &str,
        device_id: Uuid,
        upload_token: &str,
    ) -> Result<(), SyncTransportError>;
    fn presign_download(
        &self,
        access_token: &str,
        device_id: Uuid,
        content_hash: &str,
    ) -> Result<PresignDownloadResponse, SyncTransportError>;
    fn download_presigned(&self, download_url: &str) -> Result<Vec<u8>, SyncTransportError>;
}

pub struct HttpSyncTransport {
    base_url: String,
    agent: ureq::Agent,
    epoch: std::sync::OnceLock<String>,
}

impl HttpSyncTransport {
    pub fn new(base_url: &str) -> Self {
        let agent = ureq::AgentBuilder::new()
            .timeout_connect(Duration::from_secs(10))
            .timeout(Duration::from_secs(30))
            .build();
        Self {
            base_url: base_url.trim_end_matches('/').to_string(),
            agent,
            epoch: Default::default(),
        }
    }

    fn generation(&self) -> Result<&str, SyncTransportError> {
        self.epoch.get().map(String::as_str)
            .ok_or_else(|| SyncTransportError::InvalidResponse("Missing sync epoch".into()))
    }

    fn verify_epoch(&self, resp: &ureq::Response) -> Result<(), SyncTransportError> {
        if resp.header("X-Sync-Epoch") != Some(self.generation()?) {
            return Err(SyncTransportError::Conflict("sync_epoch_mismatch".into()));
        }
        Ok(())
    }

    fn url(&self, path: &str) -> String {
        format!("{}{}", self.base_url, path)
    }

    fn map_err(err: ureq::Error) -> SyncTransportError {
        match err {
            ureq::Error::Status(401 | 403, _) => SyncTransportError::Unauthorized,
            ureq::Error::Status(409, resp) => {
                let msg = resp.into_string().unwrap_or_default();
                SyncTransportError::Conflict(msg)
            }
            ureq::Error::Status(status, resp) => {
                let msg = resp.into_string().unwrap_or_default();
                SyncTransportError::Http { status, message: msg }
            }
            ureq::Error::Transport(t) => SyncTransportError::Network(t.to_string()),
        }
    }

    fn read_json<T: for<'de> Deserialize<'de>>(resp: ureq::Response) -> Result<T, SyncTransportError> {
        resp.into_json::<T>()
            .map_err(|e| SyncTransportError::InvalidResponse(e.to_string()))
    }
}

impl SyncTransport for HttpSyncTransport {
    fn health(&self) -> Result<(), SyncTransportError> {
        self.agent
            .get(&self.url("/actuator/health"))
            .call()
            .map_err(Self::map_err)?;
        Ok(())
    }

    fn get_salt(&self, email: &str) -> Result<SaltResponse, SyncTransportError> {
        let resp = self
            .agent
            .post(&self.url("/v1/auth/salt"))
            .send_json(serde_json::json!({ "email": email }))
            .map_err(Self::map_err)?;
        Self::read_json(resp)
    }

    fn register(&self, payload: &RegisterPayload) -> Result<AuthResponse, SyncTransportError> {
        let resp = self
            .agent
            .post(&self.url("/v1/auth/register"))
            .send_json(serde_json::to_value(payload).unwrap())
            .map_err(Self::map_err)?;
        Self::read_json(resp)
    }

    fn login(&self, payload: &LoginPayload) -> Result<AuthResponse, SyncTransportError> {
        let resp = self
            .agent
            .post(&self.url("/v1/auth/login"))
            .send_json(serde_json::to_value(payload).unwrap())
            .map_err(Self::map_err)?;
        Self::read_json(resp)
    }

    fn refresh(&self, refresh_token: &str, device_id: Uuid) -> Result<AuthResponse, SyncTransportError> {
        let resp = self
            .agent
            .post(&self.url("/v1/auth/refresh"))
            .send_json(serde_json::json!({
                "refresh_token": refresh_token,
                "device_id": device_id,
            }))
            .map_err(Self::map_err)?;
        Self::read_json(resp)
    }

    fn change_credentials(
        &self,
        access_token: &str,
        device_id: Uuid,
        payload: &ChangeCredentialsPayload,
    ) -> Result<(), SyncTransportError> {
        self.agent
            .put(&self.url("/v1/auth/credentials"))
            .set("Authorization", &format!("Bearer {access_token}"))
            .set("X-Device-Id", &device_id.to_string())
            .send_json(serde_json::to_value(payload).unwrap())
            .map_err(Self::map_err)?;
        Ok(())
    }

    fn recover_bundle(
        &self,
        email: &str,
        recovery_auth_key_b64: &str,
    ) -> Result<RecoverBundleResponse, SyncTransportError> {
        let resp = self
            .agent
            .post(&self.url("/v1/auth/recover/bundle"))
            .send_json(serde_json::json!({
                "email": email,
                "recovery_auth_key_b64": recovery_auth_key_b64,
            }))
            .map_err(Self::map_err)?;
        Self::read_json(resp)
    }

    fn recover(&self, payload: &RecoverPayload) -> Result<AuthResponse, SyncTransportError> {
        let resp = self
            .agent
            .post(&self.url("/v1/auth/recover"))
            .send_json(serde_json::to_value(payload).unwrap())
            .map_err(Self::map_err)?;
        Self::read_json(resp)
    }

    fn list_devices(&self, access_token: &str, device_id: Uuid) -> Result<DeviceListResponse, SyncTransportError> {
        let resp = self
            .agent
            .get(&self.url("/v1/devices"))
            .set("Authorization", &format!("Bearer {access_token}"))
            .set("X-Device-Id", &device_id.to_string())
            .call()
            .map_err(Self::map_err)?;
        Self::read_json(resp)
    }

    fn revoke_device(
        &self,
        access_token: &str,
        device_id: Uuid,
        target_device_id: Uuid,
    ) -> Result<(), SyncTransportError> {
        self.agent
            .delete(&self.url(&format!("/v1/devices/{target_device_id}")))
            .set("Authorization", &format!("Bearer {access_token}"))
            .set("X-Device-Id", &device_id.to_string())
            .call()
            .map_err(Self::map_err)?;
        Ok(())
    }

    fn sync_status(&self, token: &str, device: Uuid) -> Result<ServerStatus, SyncTransportError> {
        let resp = self.agent.get(&self.url("/v1/sync/status"))
            .set("Authorization", &format!("Bearer {token}"))
            .set("X-Device-Id", &device.to_string())
            .call().map_err(Self::map_err)?;
        let header = resp.header("X-Sync-Epoch").map(str::to_owned);
        let status: ServerStatus = Self::read_json(resp)?;
        let epoch = status.sync_epoch.to_string();
        if status.last_sync_seq < 0 || header.as_ref() != Some(&epoch)
            || self.epoch.get_or_init(|| epoch.clone()) != &epoch {
            return Err(SyncTransportError::Conflict("sync_epoch_mismatch".into()));
        }
        Ok(status)
    }

    fn push(
        &self,
        access_token: &str,
        device_id: Uuid,
        deltas: &[PushDeltaDto],
    ) -> Result<PushSyncResponse, SyncTransportError> {
        let resp = self
            .agent
            .post(&self.url("/v1/sync/push"))
            .set("Authorization", &format!("Bearer {access_token}"))
            .set("X-Sync-Epoch", self.generation()?)
            .set("X-Device-Id", &device_id.to_string())
            .send_json(serde_json::json!({ "deltas": deltas }))
            .map_err(Self::map_err)?;
        self.verify_epoch(&resp)?;
        Self::read_json(resp)
    }

    fn pull(
        &self,
        access_token: &str,
        device_id: Uuid,
        since_seq: i64,
        limit: u32,
    ) -> Result<PullSyncResponse, SyncTransportError> {
        let resp = self
            .agent
            .get(&self.url("/v1/sync/pull"))
            .set("Authorization", &format!("Bearer {access_token}"))
            .set("X-Sync-Epoch", self.generation()?)
            .set("X-Device-Id", &device_id.to_string())
            .query("since_seq", &since_seq.to_string())
            .query("limit", &limit.to_string())
            .call()
            .map_err(Self::map_err)?;
        self.verify_epoch(&resp)?;
        Self::read_json(resp)
    }

    fn presign_upload(
        &self,
        access_token: &str,
        device_id: Uuid,
        content_hash: &str,
        byte_size: u64,
        ciphertext_sha256: &str,
    ) -> Result<PresignUploadResponse, SyncTransportError> {
        let resp = self
            .agent
            .post(&self.url("/v1/blobs/presign-upload"))
            .set("Authorization", &format!("Bearer {access_token}"))
            .set("X-Sync-Epoch", self.generation()?)
            .set("X-Device-Id", &device_id.to_string())
            .send_json(serde_json::json!({
                "content_hash": content_hash,
                "byte_size": byte_size,
                "ciphertext_sha256": ciphertext_sha256,
            }))
            .map_err(Self::map_err)?;
        self.verify_epoch(&resp)?;
        Self::read_json(resp)
    }

    fn upload_presigned(&self, upload_url: &str, bytes: &[u8]) -> Result<(), SyncTransportError> {
        use base64::{Engine as _, engine::general_purpose::STANDARD};
        use sha2::{Digest, Sha256};
        let url = url::Url::parse(upload_url)
            .map_err(|e| SyncTransportError::InvalidResponse(e.to_string()))?;
        let mut put = self.agent.put(upload_url);
        if url.query_pairs().any(|(k, v)| k.eq_ignore_ascii_case("X-Amz-SignedHeaders")
            && v.split(';').any(|header| header.eq_ignore_ascii_case("x-amz-checksum-sha256"))) {
            put = put.set("x-amz-checksum-sha256", &STANDARD.encode(Sha256::digest(bytes)));
        }
        put
            .send_bytes(bytes)
            .map_err(Self::map_err)?;
        Ok(())
    }

    fn complete_upload(
        &self,
        access_token: &str,
        device_id: Uuid,
        upload_token: &str,
    ) -> Result<(), SyncTransportError> {
        let resp = self.agent
            .post(&self.url("/v1/blobs/complete-upload"))
            .set("Authorization", &format!("Bearer {access_token}"))
            .set("X-Sync-Epoch", self.generation()?)
            .set("X-Device-Id", &device_id.to_string())
            .send_json(serde_json::json!({ "upload_token": upload_token }))
            .map_err(Self::map_err)?;
        self.verify_epoch(&resp)
    }

    fn presign_download(
        &self,
        access_token: &str,
        device_id: Uuid,
        content_hash: &str,
    ) -> Result<PresignDownloadResponse, SyncTransportError> {
        let resp = self
            .agent
            .get(&self.url("/v1/blobs/presign-download"))
            .set("Authorization", &format!("Bearer {access_token}"))
            .set("X-Sync-Epoch", self.generation()?)
            .set("X-Device-Id", &device_id.to_string())
            .query("hash", content_hash)
            .call()
            .map_err(Self::map_err)?;
        self.verify_epoch(&resp)?;
        Self::read_json(resp)
    }

    fn download_presigned(&self, download_url: &str) -> Result<Vec<u8>, SyncTransportError> {
        let resp = self.agent.get(download_url).call().map_err(Self::map_err)?;
        let mut buf = Vec::new();
        resp.into_reader()
            .read_to_end(&mut buf)
            .map_err(|e| SyncTransportError::Network(e.to_string()))?;
        Ok(buf)
    }
}
