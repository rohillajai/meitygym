# Database Backup

Before publishing to shared hosting, export `goi_gym_db` from phpMyAdmin using the SQL format with structure and data enabled.

For environments with MySQL shell access:

```bash
mysqldump --single-transaction --routines --triggers -u USER -p goi_gym_db > goi_gym_db_backup.sql
mysql -u USER -p goi_gym_db < goi_gym_db_backup.sql
```

Store generated backups outside `wwwroot`.
