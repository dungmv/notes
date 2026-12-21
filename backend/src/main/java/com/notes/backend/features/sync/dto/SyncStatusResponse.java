package com.notes.backend.features.sync.dto;

import com.fasterxml.jackson.annotation.JsonProperty;
import java.util.UUID;

public record SyncStatusResponse(
    @JsonProperty("sync_epoch") UUID syncEpoch,
    @JsonProperty("last_sync_seq") long lastSyncSeq
) {}
