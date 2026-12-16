using System.Text;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace PZSE.Client.Controls;

public partial class HexViewer : UserControl
{
    private static readonly Brush OffsetBrush = new SolidColorBrush(Color.FromRgb(0x6B, 0x72, 0x80));
    private static readonly Brush AsciiBrush = new SolidColorBrush(Color.FromRgb(0x94, 0x9C, 0xAB));
    private static readonly Brush HighlightBgBrush = new SolidColorBrush(Color.FromRgb(0x5A, 0x3A, 0x1A));
    private static readonly Brush HighlightFgBrush = new SolidColorBrush(Color.FromRgb(0xFF, 0xD9, 0xA8));

    static HexViewer()
    {
        OffsetBrush.Freeze();
        AsciiBrush.Freeze();
        HighlightBgBrush.Freeze();
        HighlightFgBrush.Freeze();
    }

    public HexViewer()
    {
        InitializeComponent();
    }

    public void SetBytes(byte[] bytes, IReadOnlySet<int>? highlightOffsets = null, int maxLength = 8192)
    {
        var doc = new FlowDocument
        {
            PageWidth = 2000
        };

        var paragraph = new Paragraph
        {
            Margin = new System.Windows.Thickness(0),
            LineHeight = 18
        };

        int end = Math.Min(bytes.Length, maxLength);
        var ascii = new StringBuilder(16);
        var normalHex = new StringBuilder(48);

        void FlushNormal()
        {
            if (normalHex.Length == 0) return;
            paragraph.Inlines.Add(new Run(normalHex.ToString()));
            normalHex.Clear();
        }

        for (int row = 0; row < end; row += 16)
        {
            paragraph.Inlines.Add(new Run($"{row:x8}  ") { Foreground = OffsetBrush });
            ascii.Clear();

            for (int i = 0; i < 16; i++)
            {
                int index = row + i;
                if (index >= end)
                {
                    normalHex.Append("   ");
                    continue;
                }

                byte b = bytes[index];
                if (highlightOffsets is not null && highlightOffsets.Contains(index))
                {
                    FlushNormal();
                    paragraph.Inlines.Add(new Run($"{b:x2}")
                    {
                        Background = HighlightBgBrush,
                        Foreground = HighlightFgBrush
                    });
                    normalHex.Append(' ');
                }
                else
                {
                    normalHex.Append($"{b:x2} ");
                }

                ascii.Append(b is >= 0x20 and < 0x7f ? (char)b : '.');
            }

            FlushNormal();
            paragraph.Inlines.Add(new Run($" |{ascii}|\n") { Foreground = AsciiBrush });
        }

        if (end < bytes.Length)
        {
            paragraph.Inlines.Add(new Run($"... {bytes.Length - end} more bytes") { Foreground = OffsetBrush });
        }

        doc.Blocks.Add(paragraph);
        HexBox.Document = doc;
    }
}
