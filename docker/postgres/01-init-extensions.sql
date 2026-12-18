-- PostgreSQL extensions for BizPilot AI
-- Safe on both standard PostgreSQL 18 and pgvector-enabled PostgreSQL containers

CREATE EXTENSION IF NOT EXISTS "uuid-ossp";
CREATE EXTENSION IF NOT EXISTS "pg_trgm";

-- Optional pgvector extension (enabled automatically when available, e.g. pgvector/pgvector Docker image)
DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM pg_available_extensions WHERE name = 'vector') THEN
        CREATE EXTENSION IF NOT EXISTS vector;
    END IF;
END
$$;
