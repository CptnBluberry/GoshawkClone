using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CBE_Speaker_Manager.Models;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;

namespace CBE_Speaker_Manager.ViewModels;

public partial class ProgramsViewModel : ViewModelBase
{
    private readonly CBEContext _context;
    
    internal ObservableCollection<CbeProgram> Programs { get; } = new();
    
    [ObservableProperty]
    private string _newProgramName = "";
    
    public ProgramsViewModel()
    {
        _context = new CBEContext();
        LoadPrograms();
    }
    
    private void LoadPrograms()
    {
        Programs.Clear();
        var programs = _context.Programs.Where(p => p.IsActive).OrderBy(p => p.Name).ToList();
        foreach (var program in programs)
        {
            Programs.Add(program);
        }
    }
    
    [RelayCommand]
    private async Task AddProgramAsync()
    {
        if (string.IsNullOrWhiteSpace(NewProgramName))
        {
            return;
        }
        
        // Check for duplicate
        if (_context.Programs.Any(p => p.Name.ToLower() == NewProgramName.ToLower()))
        {
            NewProgramName = "";
            return;
        }
        
        var newProgram = new CbeProgram
        {
            Name = NewProgramName.Trim(),
            IsActive = true
        };
        
        _context.Programs.Add(newProgram);
        await _context.SaveChangesAsync();
        
        Programs.Add(newProgram);
        NewProgramName = "";
    }
    
    internal IAsyncRelayCommand<CbeProgram?> DeleteProgramCommand => 
        new AsyncRelayCommand<CbeProgram?>(DeleteProgramAsync);
    
    private async Task DeleteProgramAsync(CbeProgram? program)
    {
        if (program == null) return;
        
        // Check if program is in use
        var eventCount = _context.Events.Count(e => e.ProgramName == program.Name);
        if (eventCount > 0)
        {
            // Can't delete - programs in use
            return;
        }
        
        program.IsActive = false; // Soft delete instead of hard delete
        await _context.SaveChangesAsync();
        
        Programs.Remove(program);
    }
}
