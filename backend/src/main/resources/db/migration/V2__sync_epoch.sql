CREATE TABLE sync_epoch (
    singleton BOOLEAN PRIMARY KEY CHECK (singleton),
    epoch UUID NOT NULL DEFAULT gen_random_uuid(),
    require_header BOOLEAN NOT NULL DEFAULT TRUE
);
INSERT INTO sync_epoch(singleton) VALUES (TRUE);
