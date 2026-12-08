-- Cria os bancos locais dos tres servicos de forma idempotente.
-- Uso: psql -U postgres -p 5433 -f infra/init-db.sql
SELECT 'CREATE DATABASE clientes_db'
WHERE NOT EXISTS (SELECT FROM pg_database WHERE datname = 'clientes_db')\gexec

SELECT 'CREATE DATABASE propostas_db'
WHERE NOT EXISTS (SELECT FROM pg_database WHERE datname = 'propostas_db')\gexec

SELECT 'CREATE DATABASE cartoes_db'
WHERE NOT EXISTS (SELECT FROM pg_database WHERE datname = 'cartoes_db')\gexec
