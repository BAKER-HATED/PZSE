using System.Data;
using System.IO;
using System.Windows;
using Microsoft.Data.Sqlite;
using Microsoft.Win32;
using PZSE.Client.Binary;
using PZSE.Client.Controls;
using PZSE.Client.Trace;

namespace PZSE.Client;

public partial class MainWindow : Window
{
    public MainWindow() => InitializeComponent();

    private async void MenuItem_Click(object sender, RoutedEventArgs e)
    {
        OpenFileDialog ofd = new()
        {
            Filter = "Database Files|*.db",
            InitialDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Zomboid", "Saves")
        };

        if (ofd.ShowDialog() == true)
        {
            var conStr = new SqliteConnectionStringBuilder
            {
                DataSource = ofd.FileName,
                Mode = SqliteOpenMode.ReadOnly
            }.ToString();

            using var con = new SqliteConnection(conStr);
            await con.OpenAsync();

            if (con.State == ConnectionState.Open)
            {
                using SqliteCommand cmd = con.CreateCommand();
                cmd.CommandText = "SELECT id, name, WorldVersion, data FROM networkPlayers";

                using SqliteDataReader reader = cmd.ExecuteReader();

                while (reader.Read())
                {
                    int id = reader.GetInt32(0);
                    string name = reader.IsDBNull(1) ? "<unknown>" : reader.GetString(1);
                    int worldVersion = reader.GetInt32(2);
                    byte[] blob = (byte[])reader["data"];

                    // Здесь будем исследовать BLOB

                    var tracer = new TraceCollector();

                    var blobReader = new PlayerBlobReader(blob)
                        .SetTracer(tracer);

                    blobReader.BeginScope("IsoMovingObject", "IsoMovingObject.save()");

                    blobReader.Label("Serialize");
                    sbyte serialize = blobReader.ReadInt8();

                    blobReader.Label("ObjectID");
                    sbyte objectID = blobReader.ReadInt8();

                    blobReader.Label("OffsetX");
                    float offsetX = blobReader.ReadSingle();

                    blobReader.Label("OffsetY");
                    float offsetY = blobReader.ReadSingle();

                    blobReader.Label("X");
                    float x = blobReader.ReadSingle();

                    blobReader.Label("Y");
                    float y = blobReader.ReadSingle();

                    blobReader.Label("Z");
                    float z = blobReader.ReadSingle();

                    blobReader.Label("Direction");
                    int direction = blobReader.ReadInt32();

                    blobReader.Label("HasModData");
                    bool hasModData = blobReader.ReadBoolean();

                    blobReader.EndScope();

                    blobReader.BeginScope("IsoGameCharacter", "IsoGameCharacter.load()");

                    blobReader.Label("hasDescriptor");
                    bool hasDescriptor = blobReader.ReadBoolean();

                    if (hasDescriptor)
                    {
                        blobReader.BeginScope(
                            "descriptor (SurvivorDesc)",
                            "SurvivorDesc.load()");

                        blobReader.Label("id");
                        blobReader.ReadInt32();

                        blobReader.Label("forename");
                        blobReader.ReadString();

                        blobReader.Label("surname");
                        blobReader.ReadString();

                        blobReader.Label("torso");
                        blobReader.ReadString();

                        blobReader.Label("female (1 = true)");
                        blobReader.ReadInt32();

                        blobReader.Label("profession");
                        blobReader.ReadString();

                        blobReader.BeginScope("extra");

                        blobReader.Label("hasExtra");
                        int hasExtra = blobReader.ReadInt32();

                        if (hasExtra == 1)
                        {
                            blobReader.Label("count");
                            int extraCount = blobReader.ReadInt32();

                            for (int i = 0; i < extraCount; i++)
                            {
                                blobReader.Label($"item[{i}]");
                                blobReader.ReadString();
                            }
                        }

                        blobReader.EndScope();

                        blobReader.BeginScope("xpBoosts");

                        blobReader.Label("count");
                        int boostCount = blobReader.ReadInt32();

                        for (int i = 0; i < boostCount; i++)
                        {
                            blobReader.BeginScope($"boost[{i}]");

                            blobReader.Label("perk");
                            blobReader.ReadString();

                            blobReader.Label("level");
                            blobReader.ReadInt32();

                            blobReader.EndScope();
                        }

                        blobReader.EndScope();

                        if (worldVersion >= 208)
                        {
                            blobReader.Label("voicePrefix");
                            blobReader.ReadString();

                            blobReader.Label("voicePitch");
                            blobReader.ReadSingle();

                            blobReader.Label("voiceType");
                            blobReader.ReadInt32();
                        }

                        blobReader.EndScope();
                    }

                    TraceNode trace = blobReader.FinishTrace()!;
                    TraceView.SetTrace(trace);
                }
            }
        }
    }
}