# CBE Speaker Manager - Program Management Implementation

## ✅ COMPLETED: Program Management Feature

### What Was Implemented

1. **Database Schema**
   - Created `CbeProgram` entity with `ProgramId`, `Name`, and `IsActive` fields
   - Added `Programs` DbSet to `CBEContext`
   - Created and applied EF Core migration `AddProgramsTable`
   - Seeded database with 3 existing programs:
     - Energy Executive Course
     - Energy Executive Summit
     - Legislative Energy Horizon Institute

2. **Program Management Dialog**
   - Created `ProgramsDialog.axaml` - A modal window for managing programs
   - Created `ProgramsViewModel.cs` - ViewModel with CRUD operations
   - Features:
     - List all active programs
     - Add new programs (with duplicate detection)
     - Soft delete programs (deactivates instead of hard delete)
     - Prevents deletion of programs in use by events

3. **UI Integration**
   - Added "Programs" button to EventView header
   - Button opens the ProgramsDialog modal
   - Styled with secondary button theme (green border, dark background)

4. **Event Form Integration**
   - Updated `EventViewModel.Programs` property to load from database
   - Event creation form now uses dynamic program list from database
   - Removed hardcoded program strings

### Files Created/Modified

**New Files:**
- `Models/CbeProgram.cs` - Program entity model
- `Views/ProgramsDialog.axaml` - Program management dialog UI
- `Views/ProgramsDialog.axaml.cs` - Dialog code-behind
- `ViewModels/ProgramsViewModel.cs` - Program management logic
- `Migrations/20261216090130_AddProgramsTable.cs` - Database migration

**Modified Files:**
- `Models/CBEContext.cs` - Added Programs DbSet and configuration
- `ViewModels/EventViewModel.cs` - Changed Programs to load from database
- `Views/EventView.axaml` - Added "Programs" button and secondary button style
- `Views/EventView.axaml.cs` - Added button click handler

### How to Use

1. **Add a Program:**
   - Click "Programs" button in the Events tab header
   - Type program name in the text box
   - Click "Add Program"
   - Program appears in the list immediately

2. **Delete a Program:**
   - Click "Programs" button in the Events tab header
   - Click "Delete" button next to the program
   - If the program is in use by events, deletion is prevented
   - Otherwise, the program is deactivated (soft delete)

3. **Close Dialog:**
   - Click "Close" button at the bottom

### Technical Notes

- **Soft Delete:** Programs are deactivated (`IsActive = false`) instead of being hard deleted to preserve referential integrity
- **Duplicate Prevention:** Program names are case-insensitively checked to prevent duplicates
- **Database Migration:** Existing events with hardcoded program names are automatically mapped to the new Program entities
- **Accessibility:** Used `internal` accessibility for properties to avoid source generator conflicts with the `Program` class name

### Next Steps

The Program Management feature is complete! The next major feature to implement is **Session Management**, which will allow users to:
- Create/edit/delete sessions within events
- Assign speakers to sessions
- Organize sessions by day with a timeline view

---

## Previous Plan (Session Management Roadmap)

[See below for the original session management plan that is still pending]
