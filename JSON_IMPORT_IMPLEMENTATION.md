# JSON Import Feature - Complete Implementation

## Overview
This feature allows importing speakers and sessions from:
1. **JSON files** - Manual import using LLM-extracted data
2. **Documents** (.docx, .doc, .pdf, .txt) - Automatic extraction using MindRouter AI API

## Files Modified

### Core Implementation
- Services/MindRouterService.cs - NEW: API service for MindRouter document processing
- Services/DotEnvLoader.cs - NEW: .env file loader for environment variables
- ViewModels/JsonImportViewModel.cs - Enhanced with MindRouter processing
- ViewModels/MindRouterImportViewModel.cs - NEW: Dedicated dialog for document processing
- Views/JsonImportDialog.axaml - Simplified to focus on JSON import only
- Views/MindRouterImportDialog.axaml - NEW: Dedicated document import dialog
- Views/DataView.axaml - Removed import buttons (now in MainWindow)
- Views/MainWindow.axaml - NEW: Persistent import buttons at bottom
- Views/MainWindow.axaml.cs - Added button click handlers

### Legacy Cleanup
- Views/EventView.axaml - Commented out legacy Import button
- Views/EventView.axaml.cs - Commented out legacy import handler

## New Features

### 1. Persistent Import Buttons (MainWindow)
**Purpose**: Provide always-visible access to both import workflows

**UI Location**: Bottom of the main window, outside the tab control

**Buttons**:
- 📄 **Import from JSON** (green) - Opens JSON import dialog for manual LLM workflow
- 📝 **Import from Docs** (purple) - Opens MindRouter dialog for automatic AI processing

**Behavior**:
- Buttons are visible on all tabs (Home, Search, Events, Data)
- Clicking either button automatically switches to the Data tab
- Opens the appropriate import dialog

### 2. MindRouter AI Document Processing
**Purpose**: Automatically extract speakers and sessions from documents using AI

**How it works**:
1. User clicks "📝 Import from Docs" button
2. Dialog shows instructions for copying folder path
3. User pastes folder path containing documents (.docx, .doc, .pdf, .txt)
4. App calls MindRouter API with document text
5. AI extracts only real speakers (filters out meals, locations, logistics)
6. Speakers and sessions are imported to database

**MindRouterService.cs** provides:
- ExtractTextFromDocumentAsync() - Extracts text from various document formats
- ExtractSpeakersAndSessionsAsync() - Calls MindRouter API with extraction prompt
- ProcessDocumentAsync() - Combines extraction and AI processing

**AI Prompt Rules**:
- ONLY extract actual PEOPLE as speakers
- NOT meals, locations, times, rooms, logistics
- Look for: "Name1, Name2", "Moderator: Name", "Speaker: Name"
- Each speaker must have first AND last name

### 3. Enhanced JSON Import
**Two workflows**:

**Workflow A - Manual **(LLM)
1. Click "📄 Import from JSON" button
2. Copy prompt from dialog
3. Paste prompt + document into LLM (Claude, etc.)
4. LLM returns JSON
5. Save JSON file
6. Import JSON file in app

**Workflow B - Automatic **(MindRouter)
1. Click "📝 Import from Docs" button
2. Paste folder path with documents
3. Click "🤖 Process with MindRouter"
4. AI automatically extracts and imports speakers/sessions

## Usage Instructions

### Option 1: Process Documents with MindRouter (RECOMMENDED)
1. Click "📝 Import from Docs" button (purple button at bottom of window)
2. In Windows Explorer, right-click folder containing documents → "Copy as path"
3. Paste path into the text box (e.g., C:\Documents\Agenda)
4. Click "🤖 Process with MindRouter"
5. AI will process all documents and import speakers/sessions automatically
6. Wait for completion message showing count of imported items

**Requirements**:
- Internet connection
- Documents in folder: .docx, .doc, .pdf, or .txt
- One document per folder (or multiple documents will be processed sequentially)

### Option 2: Import JSON File (Manual LLM Workflow)
1. Click "📄 Import from JSON" button (green button at bottom of window)
2. Copy the LLM prompt from the dialog
3. Paste prompt + your document into an LLM (Claude, etc.)
4. LLM should return JSON with speakers and sessions
5. Save the JSON to a file
6. Paste the JSON file path in the dialog
7. Click "Import JSON"

## API Integration

### MindRouter API Configuration
The service uses environment variables (loaded from `.env` file):

**Environment Variables**:
- `MINDROUTER_API_KEY` - Authentication token (required)
- `MINDROUTER_BASE_URL` - Base URL (default: `https://mindrouter.uidaho.edu`)
- `MINDROUTER_TEXT_MODEL` - Model for text tasks (default: `nemotron-3-super-120b`)
- `MINDROUTER_VISION_MODEL` - Model for vision tasks (default: `default-vision`)
- `MINDROUTER_TEXT_FALLBACK` - Fallback alias (default: `default-llm`)
- `MINDROUTER_VISION_FALLBACK` - Fallback alias (default: `default-vision`)

**API Details**:
- Endpoint: `{BASE_URL}/v1/chat/completions`
- Authentication: Bearer token via `Authorization` header
- Content-Type: `application/json`
- Temperature: 0.1 (for consistent extraction)
- Max tokens: 4000
- Timeout: 300 seconds (5 minutes)

**Request Format**:
```json
{
  "model": "nemotron-3-super-120b",
  "messages": [{"role": "user", "content": "You are a data extraction assistant..."}],
  "temperature": 0.1,
  "max_tokens": 4000,
  "stream": false
}
```

### .env File Setup
1. Create/edit `.env` file in project root
2. Add your MindRouter API key:
   ```
   MINDROUTER_API_KEY=your_actual_api_key_here
   MINDROUTER_BASE_URL=https://mindrouter.uidaho.edu
   MINDROUTER_TEXT_MODEL=nemotron-3-super-120b
   ```
3. The app automatically loads this file on startup via `DotEnvLoader`

### Expected JSON Format
```json
{
  "speakers": [{"name": "David Groarke", "affiliation": "DOE-Retired", "aliases": ["D. Groarke"]}],
  "sessions": [{"title": "Changing Energy Landscape", "startTime": "09:00", "endTime": "10:00", "date": "2024-03-15", "room": "Room A", "speakerNames": ["David Groarke"], "sessionType": "Keynote"}]
}
```

## Testing

### Test MindRouter Processing
1. Create a folder with a .docx or .pdf agenda document
2. Right-click folder → "Copy as path"
3. Open app → Click "📝 Import from Docs" button
4. Paste path → Click "Process with MindRouter"
5. Verify speakers and sessions appear in Data View

### Test JSON Import
1. Use LLM to extract data from document using provided prompt
2. Save as JSON file
3. Click "📄 Import from JSON" button
4. Import via dialog
5. Verify data imported correctly

### Test .env Loading
1. Edit `.env` file with your API key
2. Run the app
3. Check console/debug output for successful loading
4. Verify API calls work (no authentication errors)

## Error Handling
- No documents found: Shows message if folder has no supported files
- API error: Shows error message with details
- Invalid JSON: Shows validation error
- Duplicate speakers: Skips speakers with matching names
- Missing API key: Shows error prompting user to configure .env file

## Future Enhancements
- Add file picker dialog for folder selection
- Batch processing for multiple folders
- Progress indicator for long-running imports
- Export to JSON feature
- Review/edit extracted data before import
- Add vision model support for image-based documents

## Notes
- MindRouter API requires internet connection
- AI models may have rate limits
- Document text extraction uses existing WordDocumentReader and PdfDocumentReader
- The system filters out common false positives (meals, locations, logistics)
- .env file is loaded once at application startup
- Environment variables can also be set system-wide (overrides .env)

---

Last Updated: December 20, 2026
Status: Complete with MindRouter AI integration and persistent UI buttons
