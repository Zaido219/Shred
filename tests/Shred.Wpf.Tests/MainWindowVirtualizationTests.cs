using System.ComponentModel;
using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Threading;
using Shred.App;
using Shred.Wpf;

namespace Shred.Wpf.Tests;

public class MainWindowVirtualizationTests
{
    private const int MaxRealizedItems = 150;

    [Fact]
    public void GroupedListVirtualizesRowsAndScrollsToEnd()
    {
        RunOnStaThread(() =>
        {
            var window = new MainWindow();
            try
            {
                window.Show();
                PumpDispatcher();
                window.UpdateLayout();
                PumpDispatcher();

                var listView = Assert.IsType<ListView>(window.FindName("FileList"));
                var view = Assert.IsAssignableFrom<ICollectionView>(listView.ItemsSource);
                Assert.True(view.CanGroup);
                var groups = Assert.IsAssignableFrom<System.Collections.IEnumerable>(view.Groups)
                    .Cast<CollectionViewGroup>()
                    .ToList();

                Assert.Equal(MainViewModel.FakeFolderCount, groups.Count);
                Assert.Equal(MainViewModel.FakeRowCount, groups.Sum(g => g.ItemCount));
                Assert.All(groups, g => Assert.Equal(25, g.ItemCount));

                var initialItems = GetVisualDescendants<ListViewItem>(listView).ToList();
                Assert.InRange(initialItems.Count, 1, MaxRealizedItems);

                var scrollViewer = GetVisualDescendants<ScrollViewer>(listView)
                    .OrderByDescending(s => s.ScrollableHeight)
                    .First();
                Assert.True(scrollViewer.ScrollableHeight > 0);

                scrollViewer.ScrollToEnd();
                PumpDispatcher();
                window.UpdateLayout();
                PumpDispatcher();

                var endItems = GetVisualDescendants<ListViewItem>(listView).ToList();
                Assert.InRange(endItems.Count, 1, MaxRealizedItems);
                Assert.True(scrollViewer.VerticalOffset > 0);
                Assert.Contains(endItems, item =>
                    item.DataContext is FakeFileRow row &&
                    row.Folder == @"C:\Fake\Folder 200");
            }
            finally
            {
                window.Close();
            }
        });
    }

    private static IEnumerable<T> GetVisualDescendants<T>(DependencyObject root)
        where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T match)
                yield return match;

            foreach (var descendant in GetVisualDescendants<T>(child))
                yield return descendant;
        }
    }

    private static void PumpDispatcher()
    {
        var frame = new DispatcherFrame();
        Dispatcher.CurrentDispatcher.BeginInvoke(
            DispatcherPriority.ApplicationIdle,
            new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
    }

    private static void RunOnStaThread(Action action)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                error = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (error is not null)
            ExceptionDispatchInfo.Capture(error).Throw();
    }
}
