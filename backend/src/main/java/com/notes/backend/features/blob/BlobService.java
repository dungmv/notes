package com.notes.backend.features.blob;

import com.notes.backend.common.security.SyncEpoch;

import com.notes.backend.common.config.NotesProperties;
import com.notes.backend.common.exception.DomainException;
import com.notes.backend.features.blob.dto.CompleteUploadRequest;
import com.notes.backend.features.blob.dto.PresignDownloadResponse;
import com.notes.backend.features.blob.dto.PresignUploadRequest;
import com.notes.backend.features.blob.dto.PresignUploadResponse;
import java.time.Duration;
import java.io.IOException;
import java.security.MessageDigest;
import java.security.NoSuchAlgorithmException;
import java.util.HexFormat;
import java.util.Base64;
import org.springframework.beans.factory.annotation.Value;
import java.time.Instant;
import java.util.UUID;
import org.springframework.http.HttpStatus;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;
import software.amazon.awssdk.services.s3.S3Client;
import software.amazon.awssdk.services.s3.model.CopyObjectRequest;
import software.amazon.awssdk.services.s3.model.DeleteObjectRequest;
import software.amazon.awssdk.services.s3.model.GetObjectRequest;
import software.amazon.awssdk.services.s3.model.HeadObjectRequest;
import software.amazon.awssdk.services.s3.model.PutObjectRequest;
import software.amazon.awssdk.services.s3.model.S3Exception;
import software.amazon.awssdk.services.s3.presigner.S3Presigner;
import software.amazon.awssdk.services.s3.presigner.model.GetObjectPresignRequest;
import software.amazon.awssdk.services.s3.presigner.model.PutObjectPresignRequest;

@Service
public class BlobService {
    private final BlobRepository blobRepository;
    private final S3Client s3Client;
    private final S3Presigner s3Presigner;
    private final String bucket;
    private final Duration presignTtl;
    private final SyncEpoch epoch;
    private final boolean signChecksum;

    public BlobService(
        BlobRepository blobRepository,
        S3Client s3Client,
        S3Presigner s3Presigner,
        SyncEpoch epoch,
        @Value("${notes.s3.sign-checksum:true}") boolean signChecksum,
        NotesProperties properties
    ) {
        this.epoch = epoch;
        this.signChecksum = signChecksum;
        this.blobRepository = blobRepository;
        this.s3Client = s3Client;
        this.s3Presigner = s3Presigner;
        this.bucket = properties.s3().bucket();
        this.presignTtl = Duration.ofSeconds(properties.s3().presignTtlSeconds());
    }

    @Transactional
    public PresignUploadResponse presignUpload(UUID userId, PresignUploadRequest req) {
        epoch.check();
        var existing = blobRepository.findUserBlob(userId, req.contentHash());
        if (existing.isPresent()) {
            var row = existing.get();
            if (row.byteSize() != req.byteSize() || !row.ciphertextSha256().equals(req.ciphertextSha256())) {
                throw new DomainException(HttpStatus.CONFLICT, "blob_conflict", "Blob xung đột checksum");
            }
            if (matches(row.storageKey(), row.byteSize(), row.ciphertextSha256())) {
                return new PresignUploadResponse(true, null, null);
            }
        }

        String token = UUID.randomUUID().toString();
        String stagingKey = "staging/" + userId + "/" + token;
        String finalKey = "blobs/" + userId + "/" + UUID.randomUUID();
        long expiresAt = Instant.now().plus(presignTtl).toEpochMilli();

        blobRepository.insertUploadToken(
            token,
            userId,
            req.contentHash(),
            req.byteSize(),
            req.ciphertextSha256(),
            stagingKey,
            finalKey,
            expiresAt
        );

        var putReq = PutObjectRequest.builder()
            .bucket(bucket)
            .key(stagingKey)
            .contentLength(req.byteSize())
            .checksumSHA256(signChecksum ? Base64.getEncoder().encodeToString(
                HexFormat.of().parseHex(req.ciphertextSha256())) : null)
            .build();
        var presigned = s3Presigner.presignPutObject(PutObjectPresignRequest.builder()
            .signatureDuration(presignTtl)
            .putObjectRequest(putReq)
            .build());
        return new PresignUploadResponse(false, presigned.url().toString(), token);
    }

    @Transactional
    public void completeUpload(UUID userId, CompleteUploadRequest req) {
        epoch.check();
        var tokenRow = blobRepository.findUploadToken(req.uploadToken(), userId)
            .orElseThrow(() -> new DomainException(
                HttpStatus.NOT_FOUND, "upload_token_not_found", "Upload token không tồn tại"
            ));
        if (tokenRow.completedAt() != null) {
            return;
        }
        long now = Instant.now().toEpochMilli();
        if (tokenRow.expiresAt() < now) {
            throw new DomainException(HttpStatus.GONE, "upload_token_expired", "Upload token đã hết hạn");
        }

        blobRepository.lockBlob(userId, tokenRow.contentHash());
        var existing = blobRepository.findUserBlob(userId, tokenRow.contentHash());
        if (existing.isPresent()) {
            var row = existing.get();
            if (row.byteSize() != tokenRow.byteSize()
                || !row.ciphertextSha256().equals(tokenRow.ciphertextSha256())) {
                throw new DomainException(HttpStatus.CONFLICT, "blob_conflict", "Blob xung đột checksum");
            }
            if (matches(row.storageKey(), row.byteSize(), row.ciphertextSha256())) {
                blobRepository.markTokenCompleted(req.uploadToken(), now);
                return;
            }
        }

        try {
            var head = s3Client.headObject(HeadObjectRequest.builder()
                .bucket(bucket)
                .key(tokenRow.stagingKey())
                .build());
            if (!Long.valueOf(tokenRow.byteSize()).equals(head.contentLength())) {
                throw new DomainException(
                    HttpStatus.BAD_REQUEST, "blob_size_mismatch", "Kích thước blob tải lên không khớp"
                );
            }
            // Never trust a second read of a staging key still writable via the PUT URL.
            s3Client.copyObject(CopyObjectRequest.builder()
                .sourceBucket(bucket)
                .sourceKey(tokenRow.stagingKey())
                .destinationBucket(bucket)
                .destinationKey(tokenRow.finalKey())
                .build());
            if (!matches(tokenRow.finalKey(), tokenRow.byteSize(), tokenRow.ciphertextSha256())) {
                s3Client.deleteObject(DeleteObjectRequest.builder().bucket(bucket).key(tokenRow.finalKey()).build());
                s3Client.deleteObject(DeleteObjectRequest.builder().bucket(bucket).key(tokenRow.stagingKey()).build());
                throw new DomainException(HttpStatus.UNPROCESSABLE_ENTITY,
                    "blob_checksum_mismatch", "Checksum ciphertext không khớp");
            }
            s3Client.deleteObject(DeleteObjectRequest.builder()
                .bucket(bucket)
                .key(tokenRow.stagingKey())
                .build());
        } catch (S3Exception ex) {
            throw new DomainException(
                HttpStatus.BAD_REQUEST, "blob_not_uploaded", "Không tìm thấy blob đã upload trên storage"
            );
        }

        blobRepository.insertUserBlob(
            userId,
            tokenRow.contentHash(),
            tokenRow.byteSize(),
            tokenRow.finalKey(),
            tokenRow.ciphertextSha256(),
            now
        );
        blobRepository.markTokenCompleted(req.uploadToken(), now);
    }

    private boolean matches(String key, long size, String sha256) {
        try (var stream = s3Client.getObject(GetObjectRequest.builder().bucket(bucket).key(key).build())) {
            var digest = MessageDigest.getInstance("SHA-256");
            byte[] buffer = new byte[65536];
            long count = 0;
            for (int read; (read = stream.read(buffer)) != -1;) {
                count += read;
                if (count > size) {
                    stream.abort();
                    return false;
                }
                digest.update(buffer, 0, read);
            }
            return count == size && HexFormat.of().formatHex(digest.digest()).equals(sha256);
        } catch (S3Exception ex) {
            if (ex.statusCode() == 404) return false;
            throw ex;
        } catch (IOException ex) {
            throw new DomainException(HttpStatus.SERVICE_UNAVAILABLE, "blob_read_failed", "Không đọc được blob");
        } catch (NoSuchAlgorithmException ex) {
            throw new IllegalStateException(ex);
        }
    }

    @Transactional
    public PresignDownloadResponse presignDownload(UUID userId, String contentHash) {
        epoch.check();
        var row = blobRepository.findUserBlob(userId, contentHash)
            .orElseThrow(() -> new DomainException(HttpStatus.NOT_FOUND, "blob_not_found", "Không tìm thấy blob"));
        var getReq = GetObjectRequest.builder()
            .bucket(bucket)
            .key(row.storageKey())
            .build();
        var presigned = s3Presigner.presignGetObject(GetObjectPresignRequest.builder()
            .signatureDuration(presignTtl)
            .getObjectRequest(getReq)
            .build());
        return new PresignDownloadResponse(presigned.url().toString());
    }
}
