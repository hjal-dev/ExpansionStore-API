using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using ExpansionStore.App.Data;

namespace ExpansionStore.App.Windows;

public class HighlightText : TextBlock
{
    public static readonly DependencyProperty FullTextProperty = DependencyProperty.Register(
        nameof(FullText),
        typeof(string),
        typeof(HighlightText),
        new PropertyMetadata("", OnChanged)
    );

    public static readonly DependencyProperty SearchedProperty = DependencyProperty.Register(
        nameof(Searched),
        typeof(string),
        typeof(HighlightText),
        new PropertyMetadata("", OnChanged)
    );

    public string FullText
    {
        get { return (string)GetValue(FullTextProperty); }
        set { SetValue(FullTextProperty, value); }
    }

    public string Searched
    {
        get { return (string)GetValue(SearchedProperty); }
        set { SetValue(SearchedProperty, value); }
    }

    private static void OnChanged(DependencyObject target, DependencyPropertyChangedEventArgs e)
    {
        ((HighlightText)target).Draw();
    }

    private void Draw()
    {
        string text = FullText ?? "";
        bool[] marked = new bool[text.Length];
        foreach (string word in ItemLibrary.WordsOf(Searched ?? ""))
        {
            int at = text.IndexOf(word, StringComparison.OrdinalIgnoreCase);
            while (at >= 0)
            {
                for (int i = at; i < at + word.Length; i++)
                {
                    marked[i] = true;
                }
                at = text.IndexOf(word, at + word.Length, StringComparison.OrdinalIgnoreCase);
            }
        }

        Inlines.Clear();
        int start = 0;
        while (start < text.Length)
        {
            int end = start;
            while (end < text.Length && marked[end] == marked[start])
            {
                end++;
            }

            Run run = new Run(text.Substring(start, end - start));
            if (marked[start])
            {
                run.Foreground = Ui.Brush("GoldBrush");
                run.FontWeight = FontWeights.SemiBold;
            }
            Inlines.Add(run);
            start = end;
        }
    }
}
