package com.notes.backend.common.security;

import com.notes.backend.common.exception.DomainException;
import jakarta.servlet.http.HttpServletRequest;
import jakarta.servlet.http.HttpServletResponse;
import java.util.UUID;
import org.springframework.http.HttpStatus;
import org.springframework.jdbc.core.simple.JdbcClient;
import org.springframework.stereotype.Component;
import org.springframework.transaction.annotation.Propagation;
import org.springframework.transaction.annotation.Transactional;

@Component
@Transactional(propagation = Propagation.MANDATORY)
public class SyncEpoch {
    private static final String HEADER = "X-Sync-Epoch";
    private final JdbcClient jdbc;
    private final HttpServletRequest request;
    private final HttpServletResponse response;

    public SyncEpoch(JdbcClient jdbc, HttpServletRequest request, HttpServletResponse response) {
        this.jdbc = jdbc;
        this.request = request;
        this.response = response;
    }

    private record Generation(UUID id, boolean required) {}

    private Generation current() {
        var value = jdbc.sql("SELECT epoch, require_header FROM sync_epoch WHERE singleton FOR SHARE")
            .query((rs, i) -> new Generation(rs.getObject(1, UUID.class), rs.getBoolean(2))).single();
        response.setHeader(HEADER, value.id().toString());
        response.setHeader("Cache-Control", "no-store");
        return value;
    }

    public UUID read() {
        return current().id();
    }

    public void check() {
        var generation = current();
        var supplied = request.getHeader(HEADER);
        if (supplied == null && generation.required()) {
            throw new DomainException(HttpStatus.PRECONDITION_REQUIRED, "sync_epoch_required", "Cần đọc thế hệ đồng bộ");
        }
        if (supplied != null && !generation.id().toString().equals(supplied)) {
            throw new DomainException(HttpStatus.CONFLICT, "sync_epoch_mismatch", "Cần đối soát lại dữ liệu");
        }
    }
}
