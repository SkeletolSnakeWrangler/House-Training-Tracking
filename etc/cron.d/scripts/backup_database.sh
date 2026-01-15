#!/bin/bash

DB_PATH="/opt/ohr/data/training.db"
BACKUP_DIR="/opt/ohr/backup_data"
DB_NAME=$(basename "$DB_PATH" .db)

RETENTION_DAYS=30
mkdir -p "$BACKUP_DIR"

LOG_FILE="$BACKUP_DIR/backup.log"

TIMESTAMP=$(date +"%Y%m%d_%H%M%S")
BACKUP_FILE="$BACKUP_DIR/${DB_NAME}_backup_$TIMESTAMP.db"

log_message() {
    echo "$(date '+%Y-%m-%d %H:%M:%S') - $1" | tee -a "$LOG_FILE"
}

if [ ! -f "$DB_PATH" ]; then
    log_message "ERROR: Source database not found at $DB_PATH"
    exit 1
fi

log_message "Creating backup: $BACKUP_FILE"
sqlite3 "$DB_PATH" ".backup '$BACKUP_FILE'"

log_message "Cleaning up backups older than $RETENTION_DAYS days"
find "$BACKUP_DIR" -name "${DB_NAME}_backup_*.db" -type f -mtime +$RETENTION_DAYS -delete

BACKUP_COUNT=$(find "$BACKUP_DIR" -name "${DB_NAME}_backup_*.db" -type f | wc -l)
log_message "Backup process completed. Total backups: $BACKUP_COUNT"
