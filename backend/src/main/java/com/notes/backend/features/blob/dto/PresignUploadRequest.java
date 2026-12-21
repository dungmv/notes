package com.notes.backend.features.blob.dto;

import com.fasterxml.jackson.annotation.JsonProperty;
import jakarta.validation.constraints.Min;
import jakarta.validation.constraints.NotBlank;
import jakarta.validation.constraints.Pattern;

public record PresignUploadRequest(
    @NotBlank @JsonProperty("content_hash") String contentHash,
    @Min(1) @JsonProperty("byte_size") long byteSize,
    @NotBlank @Pattern(regexp = "[a-f0-9]{64}")
    @JsonProperty("ciphertext_sha256") String ciphertextSha256
) {}
