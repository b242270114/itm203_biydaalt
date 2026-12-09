using Microsoft.Data.Sqlite;
using Microsoft.Web.WebView2.WinForms;

namespace RestaurantWeb;

static class Program
{
    const string Url = "http://localhost:5077";

    [STAThread]
    static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.WebHost.UseUrls(Url);
        var app = builder.Build();

        var cs = "Data Source=" + Path.Combine(AppContext.BaseDirectory, "restaurant.db");

        using (var con = new SqliteConnection(cs))
        {
            con.Open();
            var cmd = con.CreateCommand();
            cmd.CommandText = @"CREATE TABLE IF NOT EXISTS Reservations (
                Id INTEGER PRIMARY KEY AUTOINCREMENT, Name TEXT NOT NULL, Phone TEXT NOT NULL,
                Date TEXT NOT NULL, Time TEXT NOT NULL, Guests INTEGER NOT NULL,
                TableNo INTEGER NOT NULL, Note TEXT)";
            cmd.ExecuteNonQuery();
        }

        app.UseDefaultFiles();
        app.UseStaticFiles();

        app.MapGet("/api/reservations", () =>
        {
            var list = new List<object>();
            using var con = new SqliteConnection(cs);
            con.Open();
            var cmd = con.CreateCommand();
            cmd.CommandText = "SELECT Id,Name,Phone,Date,Time,Guests,TableNo,Note FROM Reservations ORDER BY Date,Time";
            using var r = cmd.ExecuteReader();
            while (r.Read())
                list.Add(new { id = r.GetInt32(0), name = r.GetString(1), phone = r.GetString(2), date = r.GetString(3),
                               time = r.GetString(4), guests = r.GetInt32(5), tableNo = r.GetInt32(6),
                               note = r.IsDBNull(7) ? "" : r.GetString(7) });
            return Results.Ok(list);
        });

        app.MapPost("/api/reservations", (Res x) =>
        {
            if (string.IsNullOrWhiteSpace(x.Name) || string.IsNullOrWhiteSpace(x.Phone) ||
                string.IsNullOrWhiteSpace(x.Date) || string.IsNullOrWhiteSpace(x.Time))
                return Results.BadRequest(new { message = "Бүх талбарыг бөглөнө үү." });

            using var con = new SqliteConnection(cs);
            con.Open();
            var chk = con.CreateCommand();
            chk.CommandText = "SELECT COUNT(*) FROM Reservations WHERE Date=@d AND Time=@t AND TableNo=@n";
            chk.Parameters.AddWithValue("@d", x.Date);
            chk.Parameters.AddWithValue("@t", x.Time);
            chk.Parameters.AddWithValue("@n", x.TableNo);
            if (Convert.ToInt32(chk.ExecuteScalar()) > 0)
                return Results.BadRequest(new { message = "Энэ ширээ тухайн цагт захиалгатай байна." });

            var cmd = con.CreateCommand();
            cmd.CommandText = "INSERT INTO Reservations (Name,Phone,Date,Time,Guests,TableNo,Note) VALUES (@a,@b,@d,@t,@g,@n,@o)";
            cmd.Parameters.AddWithValue("@a", x.Name.Trim());
            cmd.Parameters.AddWithValue("@b", x.Phone.Trim());
            cmd.Parameters.AddWithValue("@d", x.Date);
            cmd.Parameters.AddWithValue("@t", x.Time);
            cmd.Parameters.AddWithValue("@g", x.Guests);
            cmd.Parameters.AddWithValue("@n", x.TableNo);
            cmd.Parameters.AddWithValue("@o", x.Note ?? "");
            cmd.ExecuteNonQuery();
            return Results.Ok(new { message = "Захиалга амжилттай!" });
        });

        app.MapDelete("/api/reservations/{id:int}", (int id) =>
        {
            using var con = new SqliteConnection(cs);
            con.Open();
            var cmd = con.CreateCommand();
            cmd.CommandText = "DELETE FROM Reservations WHERE Id=@id";
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
            return Results.Ok();
        });

        // Сервер дотроо ажиллана, харин цонх нь программын өөрийн цонх
        app.StartAsync().GetAwaiter().GetResult();
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
        app.StopAsync().GetAwaiter().GetResult();
    }

    class MainForm : Form
    {
        public MainForm()
        {
            Text = "My Restaurant - Ширээний захиалга";
            WindowState = FormWindowState.Maximized;
            var wv = new WebView2 { Dock = DockStyle.Fill };
            Controls.Add(wv);
            Load += async (s, e) =>
            {
                await wv.EnsureCoreWebView2Async();
                wv.Source = new Uri(Url);
            };
        }
    }
}

record Res(string Name, string Phone, string Date, string Time, int Guests, int TableNo, string Note);
