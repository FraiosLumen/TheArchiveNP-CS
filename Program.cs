// go to terminal and input: cd C:\Users\Admin\Desktop\NP\ArchiveNP
//
// SETUP (once):   dotnet add package Microsoft.Data.Sqlite
// PUBLISH:        dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
//
// The database is now a single file (notes.db) stored NEXT TO the .exe,
// so you can copy the whole folder to any PC / USB drive and it just works.

using System;
using System.IO;
using Microsoft.Data.Sqlite;

class MainProgram
{
    // Database file lives in the same folder as the program.
    static string dbPath = Path.Combine(
        Path.GetDirectoryName(Environment.ProcessPath) ?? AppContext.BaseDirectory,
        "notes.db");

    // Pooling=False releases the file right after each use, so copying/backing up notes.db is safe.
    static string connString = $"Data Source={dbPath};Pooling=False";

    static void Main(string[] args)
    {
        if (!InitDb()) return;

        while (true)
        {
            Console.Clear();
            // Set borders to a darker purple
            Console.ForegroundColor = ConsoleColor.DarkCyan;
            Console.WriteLine("---------------------------------------------------------------");
            Console.WriteLine("===============================================================");
            Console.WriteLine("                                                               ");

            // Set main text to a bright purple
            Console.ForegroundColor = ConsoleColor.Magenta;
            Console.WriteLine("                        The Archive - NP                       ");
            Console.WriteLine("                 © 2025-2026, Franvayy Ioaosi                  ");
            Console.WriteLine("                                                               ");

            // Back to dark purple for the bottom border
            Console.ForegroundColor = ConsoleColor.DarkCyan;
            Console.WriteLine("===============================================================");
            Console.WriteLine("---------------------------------------------------------------");

            // Always reset so your menu options aren't purple too!
            Console.ResetColor();
            Console.Write("\n["); Console.ForegroundColor = ConsoleColor.Cyan; Console.Write("1"); Console.ResetColor(); Console.WriteLine("] Write Note");
            Console.Write("["); Console.ForegroundColor = ConsoleColor.Cyan; Console.Write("2"); Console.ResetColor(); Console.WriteLine("] Update Note");
            Console.Write("["); Console.ForegroundColor = ConsoleColor.Cyan; Console.Write("3"); Console.ResetColor(); Console.WriteLine("] Read Notes");
            Console.Write("["); Console.ForegroundColor = ConsoleColor.Cyan; Console.Write("4"); Console.ResetColor(); Console.WriteLine("] Delete Note");
            Console.Write("["); Console.ForegroundColor = ConsoleColor.DarkCyan; Console.Write("0"); Console.ResetColor(); Console.WriteLine("] Exit");
            string choice = Console.ReadLine() ?? "";

            switch (choice)
            {
                case "1": WriteNotes(); break;
                case "2": UpdateNotes(); break;
                case "3": ReadNotes(); break;
                case "4": DeleteNotes(); break;
                case "0": Environment.Exit(0); break;
                default:
                    Console.WriteLine("\nINVALID!: Input should base on the menu. Press any key...");
                    Console.ReadKey();
                    break;
            }
        }
    }

    // ------------------------------------------------------------------
    // Creates notes.db and the Notes table automatically on first run.
    // ------------------------------------------------------------------
    static bool InitDb()
    {
        try
        {
            using (SqliteConnection conn = new SqliteConnection(connString))
            {
                conn.Open();
                string createTable = @"
                    CREATE TABLE IF NOT EXISTS Notes (
                        NoteID       INTEGER PRIMARY KEY AUTOINCREMENT,
                        Title        TEXT NOT NULL,
                        NoteType     TEXT,
                        Content      TEXT NOT NULL,
                        CreationDate TEXT NOT NULL DEFAULT (datetime('now','localtime'))
                    );";
                SqliteCommand cmd = new SqliteCommand(createTable, conn);
                cmd.ExecuteNonQuery();
            }
            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[DATABASE ERROR]: Could not open or create '{dbPath}'.\n{ex.Message}");
            Console.WriteLine("Press any key to exit...");
            Console.ReadKey();
            return false;
        }
    }

    // SQLite stores dates as text, so convert back to DateTime before formatting.
    static string FormatDate(SqliteDataReader reader, string column, string format)
    {
        int ordinal = reader.GetOrdinal(column);
        if (reader.IsDBNull(ordinal)) return "";
        return reader.GetDateTime(ordinal).ToString(format);
    }

    static void WriteNotes()
    {
        Console.Clear();
        Console.WriteLine("======= NEW MULTI-LINE NOTE =======");
        Console.Write("Enter Title: ");
        string title = Console.ReadLine() ?? "Untitled";

        Console.WriteLine("\nEnter your thoughts.");
        Console.WriteLine("--- Type 'SAVE' on a new line to finish and record the note ---");

        string content = "";
        string line;

        // This loop captures every line until "SAVE" is typed
        while (true)
        {
            line = Console.ReadLine() ?? "";
            if (line.Trim().ToUpper() == "SAVE") break;
            content += line + Environment.NewLine; // Adds a real new line (\n)
        }

        if (string.IsNullOrWhiteSpace(content))
        {
            Console.WriteLine("[ERROR!]: Content cannot be empty.");
            Console.ReadKey();
            return;
        }

        try
        {
            using (SqliteConnection conn = new SqliteConnection(connString))
            {
                string query = "INSERT INTO Notes (Title, NoteType, Content, CreationDate) VALUES (@title, @type, @content, datetime('now','localtime'))";
                SqliteCommand cmd = new SqliteCommand(query, conn);
                cmd.Parameters.AddWithValue("@title", title);
                cmd.Parameters.AddWithValue("@type", "Multi-Line Text");
                cmd.Parameters.AddWithValue("@content", content);

                conn.Open();
                cmd.ExecuteNonQuery();
                Console.WriteLine("\n NOTE ADDED SUCCESSFULLY!");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"\n[DATABASE ERROR]: {ex.Message}");
        }
        Console.WriteLine("Press any key to return...");
        Console.ReadKey();
    }

    static void UpdateNotes()
    {
        Console.Clear();
        Console.WriteLine("======= EDIT NOTE =======");

        using (SqliteConnection conn = new SqliteConnection(connString))
        {
            try
            {
                conn.Open();

                // 1. DISPLAY TABLE
                string listQuery = "SELECT NoteID, Title, CreationDate FROM Notes ORDER BY CreationDate DESC, NoteID DESC";
                SqliteCommand listCmd = new SqliteCommand(listQuery, conn);
                using (SqliteDataReader reader = listCmd.ExecuteReader())
                {
                    if (!reader.HasRows) { Console.WriteLine("Archive empty."); Console.ReadKey(); return; }
                    Console.WriteLine("\nID\tTITLE\t\t\tDATE SAVED");
                    while (reader.Read())
                    {
                        string title = reader["Title"]?.ToString() ?? "Untitled";
                        Console.WriteLine($"{reader["NoteID"]}\t{title,-20}\t{FormatDate(reader, "CreationDate", "MM/dd/yyyy")}");
                    }
                }

                // 2. SELECT THE NOTE & FETCH CURRENT DATA
                Console.Write("\nEnter ID to update (0 to cancel): ");
                if (!int.TryParse(Console.ReadLine(), out int id) || id == 0) return;

                string currentTitle = "";
                string currentContent = "";

                string getOldQuery = "SELECT Title, Content FROM Notes WHERE NoteID = @id";
                SqliteCommand getOldCmd = new SqliteCommand(getOldQuery, conn);
                getOldCmd.Parameters.AddWithValue("@id", id);

                using (SqliteDataReader reader = getOldCmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        currentTitle = reader["Title"].ToString() ?? "";
                        currentContent = reader["Content"].ToString() ?? "";
                    }
                    else
                    {
                        Console.WriteLine("ID not found.");
                        Console.ReadKey();
                        return;
                    }
                }

                // 3. UPDATE TITLE
                Console.WriteLine($"\nCurrent Title: {currentTitle}");
                Console.Write("New Title (Leave blank to keep original): ");
                string? inputTitle = Console.ReadLine();
                string finalTitle = string.IsNullOrWhiteSpace(inputTitle) ? currentTitle : inputTitle;

                // 4. UPDATE CONTENT
                Console.WriteLine($"\nExisting content found ({currentContent.Length} characters).");
                Console.WriteLine("Enter New Content (Type 'SAVE' on a new line to finish).");
                Console.WriteLine("--- To keep original content, just type 'SAVE' immediately ---");

                string newContentInput = "";
                while (true)
                {
                    string line = Console.ReadLine() ?? "";
                    if (line.Trim().ToUpper() == "SAVE") break;
                    newContentInput += line + Environment.NewLine;
                }

                // If the user didn't type anything before 'SAVE', keep the old content
                string finalContent = string.IsNullOrWhiteSpace(newContentInput) ? currentContent : newContentInput;

                // 5. EXECUTE UPDATE
                string updateQuery = "UPDATE Notes SET Title = @title, Content = @content WHERE NoteID = @id";
                SqliteCommand updateCmd = new SqliteCommand(updateQuery, conn);
                updateCmd.Parameters.AddWithValue("@title", finalTitle);
                updateCmd.Parameters.AddWithValue("@content", finalContent);
                updateCmd.Parameters.AddWithValue("@id", id);

                updateCmd.ExecuteNonQuery();
                Console.WriteLine("\n CHANGES SAVED SUCCESSFULLY!");
            }
            catch (Exception ex) { Console.WriteLine($"Error: {ex.Message}"); }
        }
        Console.WriteLine("Press any key...");
        Console.ReadKey();
    }

    static void ReadNotes()
    {
        using (SqliteConnection conn = new SqliteConnection(connString))
        {
            try
            {
                conn.Open();
                string keyword = ""; // Start with no filter

                while (true)
                {
                    Console.Clear();
                    Console.WriteLine("======= VIEW NOTES =======");

                    // --- STEP 1: DISPLAY THE LIST (Filtered or All) ---
                    string listQuery;
                    if (string.IsNullOrWhiteSpace(keyword))
                    {
                        listQuery = "SELECT NoteID, Title, CreationDate FROM Notes ORDER BY CreationDate DESC, NoteID DESC";
                        Console.WriteLine("\n[ SHOWING ALL NOTES ]");
                    }
                    else
                    {
                        listQuery = "SELECT NoteID, Title, CreationDate FROM Notes WHERE Title LIKE @key OR Content LIKE @key ORDER BY CreationDate DESC, NoteID DESC";
                        Console.WriteLine($"\n[ SEARCH RESULTS FOR: '{keyword}' ]");
                    }

                    SqliteCommand listCmd = new SqliteCommand(listQuery, conn);
                    if (!string.IsNullOrWhiteSpace(keyword))
                        listCmd.Parameters.AddWithValue("@key", "%" + keyword + "%");

                    Console.WriteLine("\nID\tTITLE\t\t\tDATE SAVED");
                    Console.WriteLine("---------------------------------------------------------------");

                    using (SqliteDataReader reader = listCmd.ExecuteReader())
                    {
                        if (!reader.HasRows)
                        {
                            Console.WriteLine("No notes found.");
                        }
                        while (reader.Read())
                        {
                            string title = reader["Title"]?.ToString() ?? "Untitled";
                            string displayTitle = title.Length > 20 ? title.Substring(0, 17) + "..." : title;
                            Console.WriteLine($"{reader["NoteID"]}\t{displayTitle,-20}\t{FormatDate(reader, "CreationDate", "MM/dd/yyyy HH:mm")}");
                        }
                    }

                    // --- STEP 2: USER DECISION ---
                    Console.WriteLine("---------------------------------------------------------------");
                    Console.WriteLine("\nOPTIONS: [ID] to Read | [S] to Search | [R] to Reset/View All | [0] Back");
                    Console.Write("\nChoice: ");
                    string choice = Console.ReadLine()?.ToUpper() ?? "";

                    if (choice == "0") break;

                    // Option: Search
                    if (choice == "S")
                    {
                        Console.Write("Enter keyword: ");
                        keyword = Console.ReadLine() ?? "";
                        continue; // Loop back to show filtered results
                    }

                    // Option: Reset View
                    if (choice == "R")
                    {
                        keyword = "";
                        continue;
                    }

                    // Option: Read Note ID
                    if (int.TryParse(choice, out int id))
                    {
                        string noteQuery = "SELECT Title, Content, CreationDate FROM Notes WHERE NoteID = @id";
                        SqliteCommand noteCmd = new SqliteCommand(noteQuery, conn);
                        noteCmd.Parameters.AddWithValue("@id", id);

                        using (SqliteDataReader reader = noteCmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                Console.Clear();
                                Console.WriteLine("===============================================================");
                                Console.WriteLine($"TITLE: {reader["Title"]}");
                                Console.WriteLine($"DATE:  {FormatDate(reader, "CreationDate", "MM/dd/yyyy hh:mm tt")}");
                                Console.WriteLine("===============================================================");
                                Console.WriteLine($"\n{reader["Content"]}\n");
                                Console.WriteLine("===============================================================");
                                Console.WriteLine("Press any key to return to the list...");
                                Console.ReadKey();
                            }
                            else
                            {
                                Console.WriteLine("\n[ERROR]: ID not found. Press any key...");
                                Console.ReadKey();
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\n[DATABASE ERROR]: {ex.Message}");
                Console.ReadKey();
            }
        }
    }

    static void DeleteNotes()
    {
        Console.Clear();
        Console.WriteLine("======= DELETE NOTE =======");

        using (SqliteConnection conn = new SqliteConnection(connString))
        {
            try
            {
                conn.Open();

                // --- STEP 1: LIST NOTES FOR SELECTION ---
                string listQuery = "SELECT NoteID, Title, CreationDate FROM Notes ORDER BY NoteID ASC";
                SqliteCommand listCmd = new SqliteCommand(listQuery, conn);

                Console.WriteLine("\nID\tTITLE\t\t\tDATE SAVED");
                Console.WriteLine("---------------------------------------------------------------");

                using (SqliteDataReader reader = listCmd.ExecuteReader())
                {
                    if (!reader.HasRows)
                    {
                        Console.WriteLine("Nothing to delete.");
                        Console.WriteLine("\nPress any key to return...");
                        Console.ReadKey();
                        return;
                    }
                    while (reader.Read())
                    {
                        string title = reader["Title"]?.ToString() ?? "Untitled";
                        string displayTitle = title.Length > 20 ? title.Substring(0, 17) + "..." : title;
                        Console.WriteLine($"{reader["NoteID"]}\t{displayTitle,-20}\t{FormatDate(reader, "CreationDate", "MM/dd/yyyy")}");
                    }
                }

                // --- STEP 2: SELECT AND VERIFY TITLE ---
                Console.Write("\n\nEnter the ID of the note to DELETE (or 0 to cancel): ");
                if (!int.TryParse(Console.ReadLine(), out int id) || id == 0) return;

                string targetTitle = "";
                string checkQuery = "SELECT Title FROM Notes WHERE NoteID = @id";
                SqliteCommand checkCmd = new SqliteCommand(checkQuery, conn);
                checkCmd.Parameters.AddWithValue("@id", id);

                // Fetch the title so the user knows exactly what they are deleting
                object? result = checkCmd.ExecuteScalar();
                if (result != null)
                {
                    targetTitle = result.ToString() ?? "";
                }
                else
                {
                    Console.WriteLine("\n[ERROR]: Note ID not found.");
                    Console.ReadKey();
                    return;
                }

                // --- STEP 3: FINAL CONFIRMATION ---
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"\nWARNING: You are about to permanently delete: \"{targetTitle}\"");
                Console.ResetColor();
                Console.Write("Are you absolutely sure? (Type 'YES' to confirm): ");
                string confirm = Console.ReadLine()?.ToUpper() ?? "";

                if (confirm == "YES")
                {
                    string deleteQuery = "DELETE FROM Notes WHERE NoteID = @id";
                    SqliteCommand deleteCmd = new SqliteCommand(deleteQuery, conn);
                    deleteCmd.Parameters.AddWithValue("@id", id);

                    int rows = deleteCmd.ExecuteNonQuery();

                    if (rows > 0)
                        Console.WriteLine("\nNote deleted successfully.");
                }
                else
                {
                    Console.WriteLine("\nDeletion canceled. The note remains safe.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\n[DATABASE ERROR]: {ex.Message}");
            }
        }

        Console.WriteLine("\nPress any key to return...");
        Console.ReadKey();
    }
}


// to be implemented soon


/*
- different tables (with entries per table) per persona
- portability (can access through laptop without dotnet)  <-- DONE: publish self-contained, copy folder
*/