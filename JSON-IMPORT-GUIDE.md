# JSON Import Feature - Business School Student Guide

## 🎯 The Problem We Solved

The original app tried to **deterministically parse Word documents** to extract speaker names. This is an **impossible task** because:

- Documents have infinite formatting variations
- Session titles look like speaker names (e.g., ""Breakfast"", ""Energy Panel"")
- Logistics info gets mixed in (times, rooms, meals)
- No amount of regex or rule-writing can handle all cases

**Result**: Students were trying to ""vibecode"" an AI-solution for a problem that requires natural language understanding.

## ✅ The Solution: LLM-Assisted JSON Import

Instead of building a parser, we:

1. **Define a clean JSON schema** for speakers and sessions
2. **Use an LLM** (ChatGPT, Claude, etc.) to convert documents → JSON
3. **Import the JSON** into the app (deterministic, reliable, testable)

## 📚 How Students Should Use This

### Step 1: Copy the LLM Prompt

Click the ""📥 Import from JSON"" button in the Data tab. Copy the prompt template shown.

### Step 2: Use an LLM

Paste the prompt into ChatGPT/Claude along with your conference document (copy/paste text or upload file).

The LLM will output JSON in the exact format the app needs.

### Step 3: Review the JSON

Before importing, check the JSON:
- Are there any obvious mistakes?
- Did the LLM include meals as speakers? (it shouldn't have)
- Do all speakers have first AND last names?

### Step 4: Import

Save the JSON to a file and upload it in the dialog. The app will validate and import.

## 🎓 What Students Learn

This approach teaches:
- **Data schema design** (JSON structure)
- **Prompt engineering** (how to instruct an LLM)
- **Data validation** (checking JSON before import)
- **Separation of concerns** (LLM does NLP, app does data management)

## 🔧 Technical Details

### JSON Schema

`json
{
  ""speakers"": [
    {
      ""name"": ""David Groarke"",
      ""affiliation"": ""DOE-Retired"",
      ""aliases"": [""D. Groarke""]
    }
  ],
  ""sessions"": [
    {
      ""title"": ""Changing Energy Landscape"",
      ""startTime"": ""09:00"",
      ""endTime"": ""10:00"",
      ""date"": ""2024-03-15"",
      ""room"": ""Room A"",
      ""speakerNames"": [""David Groarke""]
    }
  ]
}
`

### Key Files Modified

- EventView.axaml - Disabled old ""Import"" button
- DataView.axaml - Added ""Import from JSON"" button
- JsonImportDialog.axaml - New dialog with instructions
- JsonImportViewModel.cs - Handles JSON parsing and import

## 💡 Why This Is Better

| Old Approach | New Approach |
|--------------|--------------|
| Try to parse any Word doc | LLM handles document parsing |
| Infinite edge cases | LLM understands context |
| ""Lunch"" becomes a speaker | LLM knows Lunch isn't a person |
| Students frustrated forever | Students learn practical AI workflow |
| Deterministic code for non-deterministic problem | Right tool for the job |

## 🚀 Future Enhancements

Students could add:
- File picker dialog for JSON upload
- Clipboard copy for prompt
- JSON validation preview before import
- Batch import from multiple JSON files
- Export to JSON (reverse workflow)

---

**Remember**: The goal isn't to build a perfect document parser. The goal is to learn how to use AI tools effectively as part of a larger system.
