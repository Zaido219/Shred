using Shred.Cli.Renderer;
using Shred.Core.DeletionHandler;
using Shred.Core.Models;

namespace Shred.Cli;

public sealed class DeletionWorkflow
{
    private readonly IDeletionService _deletionService;
    private readonly IConsoleRenderer _renderer;

    public DeletionWorkflow(IDeletionService deletionService, IConsoleRenderer renderer)
    {
        ArgumentNullException.ThrowIfNull(deletionService);
        ArgumentNullException.ThrowIfNull(renderer);

        _deletionService = deletionService;
        _renderer = renderer;
    }

    public void Execute(IReadOnlyList<FileEntry> files, bool dryRun)
    {
        ArgumentNullException.ThrowIfNull(files);

        if (files.Count == 0)
        {
            _renderer.WriteMessage("No files are available for selection.");
            return;
        }

        FileEntry? selectedFile = _renderer.ReadUserChoice(files);
        if (selectedFile is null)
        {
            WriteCancellation(dryRun);
            return;
        }

        string question = $"Do you really want to move '{selectedFile.Name}' to the Recycle Bin?";
        if (!_renderer.AskForConfirmation(question))
        {
            WriteCancellation(dryRun);
            return;
        }

        if (dryRun)
        {
            _renderer.WriteMessage($"[DRY RUN] Would move {selectedFile.Name} to the Recycle Bin.");
            return;
        }

        RecycleBinMoveResult result = _deletionService.SoftDelete(selectedFile);
        if (result.Status == RecycleBinMoveStatus.MovedToRecycleBin)
        {
            _renderer.WriteMessage(
                $"[{result.MovedAtUtc}] Moved {selectedFile.Name} from {result.OriginalPath} to Recycle Bin.");
        }
        else
        {
            _renderer.WriteMessage(
                $"[{result.MovedAtUtc}] Cannot move {selectedFile.Name} from {result.OriginalPath} to Recycle Bin. " +
                $"Status: {result.FailureReason}");
        }
    }

    public void ExecuteSuggestions(IReadOnlyList<Suggestion> suggestions, bool dryRun)
    {
        ArgumentNullException.ThrowIfNull(suggestions);

        Execute(
            suggestions.Select(suggestion => suggestion.FileEntry).ToList(),
            dryRun);
    }

    private void WriteCancellation(bool dryRun)
    {
        _renderer.WriteMessage(
            dryRun
                ? "[DRY RUN] Cancelled; no changes were made."
                : "Cancelled; no changes were made.");
    }
}
