-- GoIGymMS in-database snapshot backup for MySQL shared hosting.
-- Run before deployment from phpMyAdmin when mysqldump is unavailable.
-- For a downloadable backup, export the backup_latest_* tables afterward.

DROP TABLE IF EXISTS backup_latest_notifications;
DROP TABLE IF EXISTS backup_latest_audit_logs;
DROP TABLE IF EXISTS backup_latest_qr_passes;
DROP TABLE IF EXISTS backup_latest_attendance;
DROP TABLE IF EXISTS backup_latest_slot_allocations;
DROP TABLE IF EXISTS backup_latest_payment_verifications;
DROP TABLE IF EXISTS backup_latest_payments;
DROP TABLE IF EXISTS backup_latest_memberships;
DROP TABLE IF EXISTS backup_latest_slots;
DROP TABLE IF EXISTS backup_latest_members;
DROP TABLE IF EXISTS backup_latest_users;
DROP TABLE IF EXISTS backup_latest_roles;

CREATE TABLE backup_latest_roles AS SELECT * FROM roles;
CREATE TABLE backup_latest_users AS SELECT * FROM users;
CREATE TABLE backup_latest_members AS SELECT * FROM members;
CREATE TABLE backup_latest_slots AS SELECT * FROM slots;
CREATE TABLE backup_latest_memberships AS SELECT * FROM memberships;
CREATE TABLE backup_latest_payments AS SELECT * FROM payments;
CREATE TABLE backup_latest_payment_verifications AS SELECT * FROM payment_verifications;
CREATE TABLE backup_latest_slot_allocations AS SELECT * FROM slot_allocations;
CREATE TABLE backup_latest_attendance AS SELECT * FROM attendance;
CREATE TABLE backup_latest_qr_passes AS SELECT * FROM qr_passes;
CREATE TABLE backup_latest_audit_logs AS SELECT * FROM audit_logs;
CREATE TABLE backup_latest_notifications AS SELECT * FROM notifications;
