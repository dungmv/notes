-- Replay folder metadata once when upgrading from a client that ignores v1 folder extensions.
ALTER TABLE sync_config ADD COLUMN folder_replay_until INTEGER NOT NULL DEFAULT 0;
UPDATE sync_config SET folder_replay_until = last_server_cursor, last_server_cursor = 0;
