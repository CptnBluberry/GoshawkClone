-- Speaker History Database Schema
-- Cross-platform SQLite schema for CBE Executive Education Speaker Management
-- Works on Windows, macOS, and Linux

-- Enable foreign key support
PRAGMA foreign_keys = ON;

-- ============================================================================
-- SPEAKERS TABLE
-- Core speaker information
-- ============================================================================
CREATE TABLE IF NOT EXISTS speakers (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    name TEXT NOT NULL,
    title TEXT,
    organization TEXT,
    email TEXT,
    phone TEXT,
    bio TEXT,
    is_verified INTEGER DEFAULT 0,      -- 0 = unconfirmed, 1 = verified by coordinator
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    notes TEXT
);

-- ============================================================================
-- SPEAKER ALIASES TABLE
-- Handles name variants (e.g., "Dick Moore" / "Richard Moore", "Bob Rowe" / "Robert Rowe")
-- ============================================================================
CREATE TABLE IF NOT EXISTS speaker_aliases (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    speaker_id INTEGER NOT NULL REFERENCES speakers(id) ON DELETE CASCADE,
    alias_name TEXT NOT NULL,
    alias_type TEXT DEFAULT 'variant',  -- 'nickname', 'formal', 'typo', 'abbreviation', 'other'
    source_document TEXT,               -- Original file where alias was found
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    UNIQUE(speaker_id, alias_name)
);

-- ============================================================================
-- EVENTS TABLE
-- Program instances (e.g., "EEC 2023", "Summit 2024", "LEHI 2022")
-- ============================================================================
CREATE TABLE IF NOT EXISTS events (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    program TEXT NOT NULL,              -- 'EEC', 'Summit', 'LEHI'
    year INTEGER NOT NULL,
    location TEXT,
    venue TEXT,                         -- Specific venue name
    start_date DATE,
    end_date DATE,
    source_file TEXT,                   -- Original document path
    source_format TEXT,                 -- 'docx', 'pdf'
    notes TEXT,
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    UNIQUE(program, year)
);

-- ============================================================================
-- SESSIONS TABLE
-- Individual presentation/session records
-- ============================================================================
CREATE TABLE IF NOT EXISTS sessions (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    event_id INTEGER NOT NULL REFERENCES events(id) ON DELETE CASCADE,
    title TEXT NOT NULL,
    topic TEXT,                         -- Normalized topic (e.g., 'Electric Power 101')
    session_type TEXT DEFAULT 'presentation',  -- 'presentation', 'panel', 'tour', 'workshop', 'logistics', 'break'
    day_of_week TEXT,                   -- 'Monday', 'Tuesday', etc.
    start_time TIME,
    end_time TIME,
    duration_minutes INTEGER,           -- Calculated duration
    room TEXT,
    is_cancelled INTEGER DEFAULT 0,     -- 0 = active, 1 = cancelled
    is_logistics INTEGER DEFAULT 0,     -- 0 = actual session, 1 = meal/transport/logistics
    source_file TEXT,                   -- Original document path
    source_row TEXT,                    -- For debugging/traceability
    notes TEXT,
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- ============================================================================
-- SPEAKER SESSIONS JUNCTION TABLE
-- Many-to-many relationship: speakers can give multiple sessions
-- ============================================================================
CREATE TABLE IF NOT EXISTS speaker_sessions (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    speaker_id INTEGER NOT NULL REFERENCES speakers(id) ON DELETE CASCADE,
    session_id INTEGER NOT NULL REFERENCES sessions(id) ON DELETE CASCADE,
    role TEXT DEFAULT 'presenter',      -- 'presenter', 'co-presenter', 'moderator', 'panelist'
    order_index INTEGER DEFAULT 0,      -- Order of speakers in a multi-speaker session
    UNIQUE(speaker_id, session_id, role),
    FOREIGN KEY (speaker_id) REFERENCES speakers(id) ON DELETE CASCADE,
    FOREIGN KEY (session_id) REFERENCES sessions(id) ON DELETE CASCADE
);

-- ============================================================================
-- TOPICS TABLE (Optional normalization)
-- ============================================================================
CREATE TABLE IF NOT EXISTS topics (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    topic_name TEXT NOT NULL UNIQUE,
    category TEXT,                      -- 'Grid Operations', 'Power Generation', 'Policy', etc.
    description TEXT,
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- Add foreign key to sessions for normalized topics
ALTER TABLE sessions ADD COLUMN topic_id INTEGER REFERENCES topics(id);

-- ============================================================================
-- DUPLICATE FLAGS TABLE
-- Track potential duplicate speakers flagged for review

-- ============================================================================
-- INDEXES FOR PERFORMANCE
-- ============================================================================

-- Speaker search indexes
CREATE INDEX IF NOT EXISTS idx_speakers_name ON speakers(name);
CREATE INDEX IF NOT EXISTS idx_speakers_organization ON speakers(organization);
CREATE INDEX IF NOT EXISTS idx_speaker_aliases_name ON speaker_aliases(alias_name);

-- Event indexes
CREATE INDEX IF NOT EXISTS idx_events_program_year ON events(program, year);
CREATE INDEX IF NOT EXISTS idx_events_dates ON events(start_date, end_date);

-- Session indexes
CREATE INDEX IF NOT EXISTS idx_sessions_event ON sessions(event_id);
CREATE INDEX IF NOT EXISTS idx_sessions_topic ON sessions(topic);
CREATE INDEX IF NOT EXISTS idx_sessions_type ON sessions(session_type);
CREATE INDEX IF NOT EXISTS idx_sessions_dates ON sessions(start_time, end_time);

-- Speaker-session junction indexes
CREATE INDEX IF NOT EXISTS idx_speaker_sessions_speaker ON speaker_sessions(speaker_id);
CREATE INDEX IF NOT EXISTS idx_speaker_sessions_session ON speaker_sessions(session_id);

-- ============================================================================
-- VIEWS FOR COMMON QUERIES
-- ============================================================================

-- View: Complete speaker history with aggregated stats
CREATE VIEW IF NOT EXISTS v_speaker_history AS
SELECT 
    s.id AS speaker_id,
    s.name AS speaker_name,
    s.title,
    s.organization,
    s.is_verified,
    COUNT(DISTINCT ss.session_id) AS total_sessions,
    COUNT(DISTINCT se.id) AS total_events,
    COALESCE(SUM(ses.duration_minutes), 0) AS total_minutes,
    GROUP_CONCAT(DISTINCT se.program || ' ' || se.year) AS events_spoken,
    GROUP_CONCAT(DISTINCT ses.topic) AS topics_presented,
    MAX(se.end_date) AS last_spoken_date
FROM speakers s
LEFT JOIN speaker_sessions ss ON s.id = ss.speaker_id
LEFT JOIN sessions ses ON ss.session_id = ses.id
LEFT JOIN events se ON ses.event_id = se.id
WHERE ses.is_cancelled = 0 AND ses.is_logistics = 0
GROUP BY s.id, s.name, s.title, s.organization, s.is_verified;

-- View: Sessions with all speaker names (for display)
CREATE VIEW IF NOT EXISTS v_sessions_with_speakers AS
SELECT 
    ses.id AS session_id,
    ses.title,
    ses.topic,
    ses.session_type,
    ses.start_time,
    ses.end_time,
    ses.duration_minutes,
    ev.program,
    ev.year,
    ev.location,
    GROUP_CONCAT(s.name || COALESCE(' (' || s.title || ')', ''), '; ') AS speakers
FROM sessions ses
JOIN events ev ON ses.event_id = ev.id
LEFT JOIN speaker_sessions ss ON ses.id = ss.session_id
LEFT JOIN speakers s ON ss.speaker_id = s.id
WHERE ses.is_logistics = 0
GROUP BY ses.id;

-- ============================================================================
-- TRIGGERS FOR AUTO-UPDATE TIMESTAMPS
-- ============================================================================

CREATE TRIGGER IF NOT EXISTS trg_speakers_updated 
AFTER UPDATE ON speakers
BEGIN
    UPDATE speakers SET updated_at = CURRENT_TIMESTAMP WHERE id = NEW.id;
END;

CREATE TRIGGER IF NOT EXISTS trg_events_updated 
AFTER UPDATE ON events
BEGIN
    UPDATE events SET updated_at = CURRENT_TIMESTAMP WHERE id = NEW.id;
END;

CREATE TRIGGER IF NOT EXISTS trg_sessions_updated 
AFTER UPDATE ON sessions
BEGIN
    UPDATE sessions SET updated_at = CURRENT_TIMESTAMP WHERE id = NEW.id;
END;

-- ============================================================================
CREATE TABLE IF NOT EXISTS duplicate_flags (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    speaker_id_1 INTEGER NOT NULL REFERENCES speakers(id) ON DELETE CASCADE,
    speaker_id_2 INTEGER NOT NULL REFERENCES speakers(id) ON DELETE CASCADE,
    reason TEXT,                        -- 'similar_name', 'same_organization', 'manual_review'
    confidence_score REAL,              -- 0.0 to 1.0 (AI confidence if auto-detected)
    status TEXT DEFAULT 'pending',      -- 'pending', 'merged', 'dismissed'
    reviewed_by TEXT,                   -- Coordinator name
    reviewed_at TIMESTAMP,
    notes TEXT,
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    UNIQUE(speaker_id_1, speaker_id_2)
);

-- ============================================================================
-- IMPORT LOGS TABLE
-- Track document import history for debugging
-- ============================================================================
CREATE TABLE IF NOT EXISTS import_logs (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    source_file TEXT NOT NULL,
    import_date TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    records_created INTEGER DEFAULT 0,
    records_updated INTEGER DEFAULT 0,
    errors TEXT,                        -- JSON array of error messages
    status TEXT DEFAULT 'completed',    -- 'completed', 'partial', 'failed'
    notes TEXT
);

);
