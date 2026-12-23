# Speaker History Database Schema

## Overview

This document describes the SQLite database schema for the CBE Executive Education Speaker History application.

- **EEC** (Energy Executive Course)
- **Summit** (Energy Executive Summit)
- **LEHI** (Legislative Energy Horizon Institute)

### Technology Stack: SQLite, .NET 9, Avalonia UI

---

## Tables

### 1. speakers

| Column | Type | Constraints | Description |
|--------|------|-------------|-------------|
| id | INTEGER | PRIMARY KEY | Unique speaker identifier |
| name | TEXT | NOT NULL | Full name |
| title | TEXT | | Professional title |
| organization | TEXT | | Company/institution |
| email | TEXT | | Contact email |
| phone | TEXT | | Contact phone |
| bio | TEXT | | Biography |
| is_verified | INTEGER | DEFAULT 0 | 0=unconfirmed, 1=verified |
| created_at | TIMESTAMP | DEFAULT CURRENT_TIMESTAMP | Creation time |
| updated_at | TIMESTAMP | DEFAULT CURRENT_TIMESTAMP | Update time |
| notes | TEXT | | Internal notes |

---

### 2. speaker_aliases

| Column | Type | Constraints | Description |
|--------|------|-------------|-------------|
| id | INTEGER | PRIMARY KEY | Unique alias ID |
| speaker_id | INTEGER | NOT NULL, FK->speakers(id) | Link to speaker |
| alias_name | TEXT | NOT NULL | Alternative name |
| alias_type | TEXT | DEFAULT variant | nickname/formal/typo/abbreviation |
| source_document | TEXT | | Original file |
| created_at | TIMESTAMP | DEFAULT CURRENT_TIMESTAMP | Creation time |

---

### 3. events

| Column | Type | Constraints | Description |
|--------|------|-------------|-------------|
| id | INTEGER | PRIMARY KEY | Unique event ID |
| program | TEXT | NOT NULL | EEC/Summit/LEHI |
| year | INTEGER | NOT NULL | Event year |
| location | TEXT | | City/State |
| venue | TEXT | | Venue name |
| start_date | DATE | | Start date |
| end_date | DATE | | End date |
| source_file | TEXT | | Original document |
| source_format | TEXT | | docx/pdf |
| notes | TEXT | | Additional info |
| created_at | TIMESTAMP | DEFAULT CURRENT_TIMESTAMP | Creation time |
| updated_at | TIMESTAMP | DEFAULT CURRENT_TIMESTAMP | Update time |

**Unique:** (program, year)

---

### 4. sessions

| Column | Type | Constraints | Description |
|--------|------|-------------|-------------|
| id | INTEGER | PRIMARY KEY | Unique session ID |
| event_id | INTEGER | NOT NULL, FK->events(id) | Parent event |
| title | TEXT | NOT NULL | Session title |
| topic | TEXT | | Topic name |
| topic_id | INTEGER | FK->topics(id) | Normalized topic |
| session_type | TEXT | DEFAULT presentation | presentation/panel/tour/workshop/logistics |
| day_of_week | TEXT | | Monday/Tuesday/etc |
| start_time | TIME | | Start time |
| end_time | TIME | | End time |
| duration_minutes | INTEGER | | Duration |
| room | TEXT | | Room name |
| is_cancelled | INTEGER | DEFAULT 0 | 0=active, 1=cancelled |
| is_logistics | INTEGER | DEFAULT 0 | 0=session, 1=meal/transport |
| source_file | TEXT | | Original document |
| source_row | TEXT | | Debug info |
| notes | TEXT | | Additional info |
| created_at | TIMESTAMP | DEFAULT CURRENT_TIMESTAMP | Creation time |
| updated_at | TIMESTAMP | DEFAULT CURRENT_TIMESTAMP | Update time |

---

### 5. speaker_sessions

| Column | Type | Constraints | Description |
|--------|------|-------------|-------------|
| id | INTEGER | PRIMARY KEY | Unique junction ID |
| speaker_id | INTEGER | NOT NULL, FK->speakers(id) | Speaker |
| session_id | INTEGER | NOT NULL, FK->sessions(id) | Session |
| role | TEXT | DEFAULT presenter | presenter/co-presenter/moderator/panelist |
| order_index | INTEGER | DEFAULT 0 | Multi-speaker order |

**Unique:** (speaker_id, session_id, role)

---

### 6. topics

| Column | Type | Constraints | Description |
|--------|------|-------------|-------------|
| id | INTEGER | PRIMARY KEY | Unique topic ID |
| topic_name | TEXT | NOT NULL, UNIQUE | Normalized topic name |
| category | TEXT | | Category |
| description | TEXT | | Description |
| created_at | TIMESTAMP | DEFAULT CURRENT_TIMESTAMP | Creation time |

---

### 7. duplicate_flags

| Column | Type | Constraints | Description |
|--------|------|-------------|-------------|
| id | INTEGER | PRIMARY KEY | Unique flag ID |
| speaker_id_1 | INTEGER | NOT NULL, FK->speakers(id) | First speaker |
| speaker_id_2 | INTEGER | NOT NULL, FK->speakers(id) | Second speaker |
| reason | TEXT | | similar_name/same_organization/manual_review |
| confidence_score | REAL | 0.0-1.0 | AI confidence |
| status | TEXT | DEFAULT pending | pending/merged/dismissed |
| reviewed_by | TEXT | | Reviewer name |
| reviewed_at | TIMESTAMP | | Review time |
| notes | TEXT | | Review notes |
| created_at | TIMESTAMP | DEFAULT CURRENT_TIMESTAMP | Creation time |

---

### 8. import_logs

| Column | Type | Constraints | Description |
|--------|------|-------------|-------------|
| id | INTEGER | PRIMARY KEY | Unique log ID |
| source_file | TEXT | NOT NULL | Original document |
| import_date | TIMESTAMP | DEFAULT CURRENT_TIMESTAMP | Import time |
| records_created | INTEGER | DEFAULT 0 | New records |
| records_updated | INTEGER | DEFAULT 0 | Updated records |
| errors | TEXT | | Error messages |
| status | TEXT | DEFAULT completed | completed/partial/failed |
| notes | TEXT | | Additional info |

---

## Indexes

| Index Name | Table | Column(s) | Purpose |
|------------|-------|-----------|---------|
| idx_speakers_name | speakers | name | Fast name searches |
| idx_events_program_year | events | program, year | Event filtering |
| idx_sessions_event | sessions | event_id | Event-to-sessions |
| idx_speaker_sessions_speaker | speaker_sessions | speaker_id | Speaker history |

---

## Common Queries

### Search Speaker by Name (including aliases)
```sql
SELECT DISTINCT s.* FROM speakers s
LEFT JOIN speaker_aliases sa ON s.id = sa.speaker_id
WHERE s.name LIKE "%Moore%" OR sa.alias_name LIKE "%Moore%";
```

---

## Related Files

- `src/SpeakerHistory.Core/Database/schema.sql` - SQL schema definition
- `src/SpeakerHistory.Core/Models/DatabaseModels.cs` - C# entity classes
- `src/SpeakerHistory.Core/Database/DatabaseHelper.cs` - Database access layer

---

## Revision History

| Version | Date | Author | Changes |
|---------|------|--------|---------|
| 1.0 | 2026-10-12 | Cline | Initial schema for CBE Speaker History application |
