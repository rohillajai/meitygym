-- Run once on an existing GoIGymMS database before deploying Sprints 4-7.
-- Resolve duplicate member allocations first if this statement reports duplicates.

ALTER TABLE slot_allocations
    ADD UNIQUE INDEX ux_slot_allocations_member_id (member_id);
