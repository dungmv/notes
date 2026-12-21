-- Run after restoring both stores, before admitting clients.
BEGIN;
UPDATE sync_epoch SET epoch = gen_random_uuid(), require_header = TRUE RETURNING epoch;
DELETE FROM blob_upload_tokens;
COMMIT;
