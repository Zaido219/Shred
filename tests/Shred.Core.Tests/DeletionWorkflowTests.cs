using Shred.Cli;
using Shred.Cli.Renderer;
using Shred.Core.DeletionHandler;
using Shred.Core.Models;

namespace Shred.Core.Tests;

public class DeletionWorkflowTests
{
    [Fact]
    public void Execute_WhenSuggestionIsConfirmed_DeletesTheSelectedFile()
    {
        var firstSuggestion = CreateFileEntry("first.tmp");
        var selectedSuggestion = CreateFileEntry("selected.tmp");
        var suggestions = new[] { firstSuggestion, selectedSuggestion };
        var renderer = new FakeConsoleRenderer(selectedSuggestion, confirm: true);
        var deletionService = new FakeDeletionService();
        var workflow = new DeletionWorkflow(deletionService, renderer);

        workflow.Execute(suggestions, dryRun: false);

        Assert.Equal(suggestions, renderer.OfferedFiles);
        Assert.Same(selectedSuggestion, deletionService.ReceivedFile);
        Assert.Equal(1, renderer.ConfirmationRequests);
    }

    [Fact]
    public void Execute_WhenConfirmationIsDeclined_DoesNotDelete()
    {
        var file = CreateFileEntry("selected.tmp");
        var renderer = new FakeConsoleRenderer(file, confirm: false);
        var deletionService = new FakeDeletionService();
        var workflow = new DeletionWorkflow(deletionService, renderer);

        workflow.Execute([file], dryRun: false);

        Assert.Null(deletionService.ReceivedFile);
        Assert.Equal(1, renderer.ConfirmationRequests);
    }

    [Fact]
    public void Execute_WhenDryRunIsConfirmed_DoesNotCallDeletionService()
    {
        var file = CreateFileEntry("selected.tmp");
        var renderer = new FakeConsoleRenderer(file, confirm: true);
        var deletionService = new FakeDeletionService();
        var workflow = new DeletionWorkflow(deletionService, renderer);
        workflow.Execute([file], dryRun: true);

        Assert.Null(deletionService.ReceivedFile);
        Assert.Contains(
            "[DRY RUN] Would move selected.tmp",
            string.Join(Environment.NewLine, renderer.Messages));
    }

    [Fact]
    public void Execute_WhenNoSuggestionsAreAvailable_DoesNotPromptOrDelete()
    {
        var renderer = new FakeConsoleRenderer(null, confirm: true);
        var deletionService = new FakeDeletionService();
        var workflow = new DeletionWorkflow(deletionService, renderer);

        workflow.Execute(Array.Empty<FileEntry>(), dryRun: false);

        Assert.Empty(renderer.OfferedFiles);
        Assert.Equal(0, renderer.ConfirmationRequests);
        Assert.Null(deletionService.ReceivedFile);
    }

    private static FileEntry CreateFileEntry(string name)
    {
        DateTime createdUtc = DateTime.UnixEpoch;
        return new FileEntry(
            Path.Combine("suggestions", name),
            name,
            Path.GetExtension(name),
            1,
            createdUtc,
            createdUtc,
            createdUtc);
    }

    private sealed class FakeConsoleRenderer : IConsoleRenderer
    {
        private readonly FileEntry? _selectedFile;
        private readonly bool _confirm;

        public List<FileEntry> OfferedFiles { get; private set; } = [];
        public List<string> Messages { get; } = [];
        public int ConfirmationRequests { get; private set; }

        public FakeConsoleRenderer(FileEntry? selectedFile, bool confirm)
        {
            _selectedFile = selectedFile;
            _confirm = confirm;
        }

        public void Render(
            IEnumerable<IGrouping<string, FileEntry>> folders,
            SortOptions sortOptions,
            int totalScannedFiles)
        {
        }

        public void RenderSuggestions(IReadOnlyList<Suggestion> suggestions)
        {
        }

        public FileEntry? ReadUserChoice(IReadOnlyList<FileEntry> files)
        {
            OfferedFiles = files.ToList();
            return _selectedFile;
        }

        public bool AskForConfirmation(string question)
        {
            ConfirmationRequests++;
            return _confirm;
        }

        public void WriteMessage(string message) => Messages.Add(message);
    }

    private sealed class FakeDeletionService : IDeletionService
    {
        public FileEntry? ReceivedFile { get; private set; }

        public RecycleBinMoveResult SoftDelete(FileEntry fileEntry)
        {
            ReceivedFile = fileEntry;
            return new RecycleBinMoveResult(
                fileEntry.Path,
                RecycleBinMoveStatus.MovedToRecycleBin,
                DateTime.UtcNow);
        }
    }
}
