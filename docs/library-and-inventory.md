# Phase 7 — Library and Inventory

## Scope
- Library catalogue with unique ISBN and copy counts.
- Issue/return workflow with due dates, overdue indicators and a five-active-loan limit per student.
- Inventory catalogue with SKU, unit, opening balance, reorder threshold and unit cost.
- Stock receipt, issue and absolute adjustment movements with a balance-after audit trail.
- Stimulsoft reports: `library` and `inventory`.

## API
All routes require an Admin or Staff JWT role.
- `GET /api/resources/overview`
- `GET|POST /api/resources/books`
- `GET|POST /api/resources/loans`
- `POST /api/resources/loans/{id}/return`
- `GET|POST /api/resources/inventory`
- `POST /api/resources/inventory/{id}/movements`
- `GET /api/resources/inventory/{id}/movements`

Movement types: `Receipt` adds stock, `Issue` subtracts stock, and `Adjustment` sets the resulting stock to the supplied quantity. All movement quantities must be positive.

## Database upgrade
Back up the Phase 6 database and run `database/phase7-migration.sql` once. The migration is guarded so existing tables are not recreated.

## Notes
The initial version does not implement barcode scanning, supplier purchase orders, fines, email/SMS reminders, or multi-warehouse transfers. Concurrent stock updates should be upgraded to optimistic concurrency or transactional row locking before high-volume production use.
