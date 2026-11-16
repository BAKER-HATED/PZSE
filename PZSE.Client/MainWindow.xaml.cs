using System.Windows;
using PZSE.Client.Binary;

namespace PZSE.Client;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();


        var writer = new PlayerBlobWriter();

        writer
            .WriteInt8(-42)
            .WriteBoolean(true)
            .WriteInt16(12345)
            .WriteInt32(123456789)
            .WriteInt64(9876543210123L)
            .WriteSingle(123.456f)
            .WriteDouble(9876.54321)
            .WriteChar('Z')
            .WriteString("Project Zomboid")
            .WriteString("Привет, мир!")
            .WriteBytes([0xDE, 0xAD, 0xBE, 0xEF]);

        // Получаем готовый бинарный массив
        byte[] blob = writer.ToArray();

        // Читаем записанные данные
        var reader = new PlayerBlobReader(blob);

        sbyte int8 = reader.ReadInt8();
        bool boolean = reader.ReadBoolean();
        short int16 = reader.ReadInt16();
        int int32 = reader.ReadInt32();
        long int64 = reader.ReadInt64();
        float single = reader.ReadSingle();
        double doubleValue = reader.ReadDouble();
        char character = reader.ReadChar();
        string string1 = reader.ReadString();
        string string2 = reader.ReadString();
        byte[] bytes = reader.ReadBytes(4).ToArray();

        TraceView.SetTrace(writer.FinishTrace()!);
    }
}