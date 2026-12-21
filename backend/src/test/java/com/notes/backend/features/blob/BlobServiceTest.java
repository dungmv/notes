package com.notes.backend.features.blob;

import static org.junit.jupiter.api.Assertions.*;
import static org.mockito.Mockito.*;

import com.notes.backend.common.config.NotesProperties;
import com.notes.backend.common.exception.DomainException;
import com.notes.backend.common.security.SyncEpoch;
import com.notes.backend.features.blob.dto.CompleteUploadRequest;
import java.io.ByteArrayInputStream;
import java.util.Optional;
import java.util.UUID;
import org.junit.jupiter.api.Test;
import software.amazon.awssdk.core.ResponseInputStream;
import software.amazon.awssdk.services.s3.S3Client;
import software.amazon.awssdk.services.s3.model.*;
import software.amazon.awssdk.services.s3.presigner.S3Presigner;

class BlobServiceTest {
    @Test
    void checksBytesOfPrivateCopyEvenWhenStagingChangesAfterHead() {
        var db = mock(BlobRepository.class);
        var s3 = mock(S3Client.class);
        var epoch = mock(SyncEpoch.class);
        var props = new NotesProperties(null, new NotesProperties.S3Properties(
            "http://localhost", "test", "bucket", "", "", true, 60));
        var service = new BlobService(db, s3, mock(S3Presigner.class), epoch, false, props);
        var user = UUID.randomUUID();
        var token = new BlobRepository.UploadTokenRow("id", 1,
            "ca978112ca1bbdcafac231b39a23dc4da786eff8147c4e72b9807785afee48bb",
            "staging", "private", Long.MAX_VALUE, null);
        when(db.findUploadToken("test", user)).thenReturn(Optional.of(token));
        when(s3.headObject(any(HeadObjectRequest.class))).thenReturn(
            HeadObjectResponse.builder().contentLength(1L).build());
        var privateCopy = GetObjectRequest.builder().bucket("bucket").key("private").build();
        when(s3.getObject(privateCopy)).thenReturn(new ResponseInputStream<>(
            GetObjectResponse.builder().build(), new ByteArrayInputStream(new byte[] {'b'})));
        var error = assertThrows(DomainException.class,
            () -> service.completeUpload(user, new CompleteUploadRequest("test")));
        assertEquals(422, error.getStatus().value());
        assertEquals("blob_checksum_mismatch", error.getCode());
        var order = inOrder(s3);
        order.verify(s3).copyObject(any(CopyObjectRequest.class));
        order.verify(s3).getObject(privateCopy);
        order.verify(s3).deleteObject(DeleteObjectRequest.builder().bucket("bucket").key("private").build());
        verify(db, never()).insertUserBlob(any(), any(), anyLong(), any(), any(), anyLong());
        verify(db, never()).markTokenCompleted(any(), anyLong());
    }
}
