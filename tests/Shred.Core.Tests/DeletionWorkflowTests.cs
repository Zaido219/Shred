using Shred.Cli;
using Shred.Cli.Renderer;
using Shred.Core.DeletionHandler;
using Shred.Core.Models;

namespace Shred.Core.Tests;

public class DeletionWorkflowTests
{
    [Fact]
    public void ExecuteSuggestions_WhenConfirmed_DeletesTheSelectedSuggestionFile()
    {
        var firstSuggestion = CreateSuggestion("first.tmp");
        var selectedSuggestion = CreateSuggestion("selected.tmp");
        var suggestions = new[] { firstSuggestion, selectedSuggestion };
        var renderer = new FakeConsoleRenderer(selectedSuggestion.FileEntry, confirm: true);
        var deletionService = new FakeDeletionService();
        var workflow = new DeletionWorkflow(deletionService, renderer);

        workflow.ExecuteSuggestions(suggestions, dryRun: false);

        Assert.Equal(suggestions.Select(suggestion => suggestion.FileEntry), renderer.OfferedFiles);
        Assert.Same(selectedSuggestion.FileEntry, deletionService.ReceivedFile);
        Assert.Equal(1, deletionService.CallCount);
        Assert.Equal(1, renderer.ConfirmationRequests);
    }

    [Fact]
    public void ExecuteSuggestions_WhenConfirmationIsDeclined_DoesNotDelete()
    {
        var suggestion = CreateSuggestion("selected.tmp");
        var renderer = new FakeConsoleRenderer(suggestion.FileEntry, confirm: false);
        var deletionService = new FakeDeletionService();
        var workflow = new DeletionWorkflow(deletionService, renderer);

        workflow.ExecuteSuggestions([suggestion], dryRun: false);

        Assert.Null(deletionService.ReceivedFile);
        Assert.Equal(0, deletionService.CallCount);
        Assert.Equal(1, renderer.ConfirmationRequests);
    }

    [Fact]
    public void ExecuteSuggestions_WhenSelectionIsCancelled_DoesNotAskForConfirmation()
    {
        var suggestion = CreateSuggestion("selected.tmp");
        var renderer = new FakeConsoleRenderer(null, confirm: true);
        var deletionService = new FakeDeletionService();
        var workflow = new DeletionWorkflow(deletionService, renderer);

        workflow.ExecuteSuggestions([suggestion], dryRun: false);

        Assert.Single(renderer.OfferedFiles);
        Assert.Equal(0, renderer.ConfirmationRequests);
        Assert.Equal(0, deletionService.CallCount);
    }

    [Fact]
    public void ExecuteSuggestions_WhenDryRunIsConfirmed_DoesNotCallDeletionService()
    {
        var suggestion = CreateSuggestion("selected.tmp");
        var renderer = new FakeConsoleRenderer(suggestion.FileEntry, confirm: true);
        var deletionService = new FakeDeletionService();
        var workflow = new DeletionWorkflow(deletionService, renderer);
        workflow.ExecuteSuggestions([suggestion], dryRun: true);

        Assert.Null(deletionService.ReceivedFile);
        Assert.Equal(0, deletionService.CallCount);
        Assert.Equal(1, renderer.ConfirmationRequests);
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

        workflow.ExecuteSuggestions(Array.Empty<Suggestion>(), dryRun: false);

        Assert.Empty(renderer.OfferedFiles);
        Assert.Equal(0, renderer.ConfirmationRequests);
        Assert.Equal(0, deletionService.CallCount);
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

    private static Suggestion CreateSuggestion(string name)
    {
        var file = CreateFileEntry(name);
        return new Suggestion(file)
        {
            Reasons = [new Reason { RuleId = "test", Text = "Test suggestion", Weight = 1 }],
            confidence = Confidence.Medium,
            tier = Tier.Established
        };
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
        public int CallCount { get; private set; }

        public RecycleBinMoveResult SoftDelete(FileEntry fileEntry)
        {
            CallCount++;
            ReceivedFile = fileEntry;
            return new RecycleBinMoveResult(
                fileEntry.Path,
                RecycleBinMoveStatus.MovedToRecycleBin,
                DateTime.UtcNow);
        }
    }
}
