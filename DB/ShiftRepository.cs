using bookstore.Models.Entities;
using bookstore.Models.Enums;
using Microsoft.Data.Sqlite;

namespace bookstore.DB;

public static class ShiftRepository
{
    public static List<Shift> GetAll()
    {
        using var connection = DbManager.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT ShiftID, UserID, OpenedAt, ClosedAt, StartingCash, EndingCash, Status
            FROM Shifts
            ORDER BY OpenedAt DESC
            """;

        var shifts = new List<Shift>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            shifts.Add(new Shift
            {
                ShiftId = reader.GetInt32(0),
                UserId = reader.GetInt32(1),
                OpenedAt = DateTime.Parse(reader.GetString(2)),
                ClosedAt = reader.IsDBNull(3) ? null : DateTime.Parse(reader.GetString(3)),
                StartingCash = reader.GetDecimal(4),
                EndingCash = reader.IsDBNull(5) ? null : reader.GetDecimal(5),
                Status = Enum.Parse<ShiftStatus>(reader.GetString(6))
            });
        }

        return shifts;
    }

    public static Shift? GetOpenShiftForUser(int userId)
    {
        using var connection = DbManager.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT ShiftID, UserID, OpenedAt, ClosedAt, StartingCash, EndingCash, Status
            FROM Shifts
            WHERE UserID = @userId AND Status = 'Open'
            ORDER BY OpenedAt DESC
            LIMIT 1
            """;
        command.Parameters.AddWithValue("@userId", userId);

        using var reader = command.ExecuteReader();
        if (!reader.Read())
            return null;

        return MapShift(reader);
    }

    public static Shift OpenShift(int userId, decimal startingCash = 0)
    {
        var openedAt = DateTime.Now;
        var openedAtText = openedAt.ToString("yyyy-MM-dd HH:mm:ss");

        using var connection = DbManager.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO Shifts (UserID, OpenedAt, StartingCash, Status)
            VALUES (@userId, @openedAt, @startingCash, 'Open');
            SELECT last_insert_rowid();
            """;
        command.Parameters.AddWithValue("@userId", userId);
        command.Parameters.AddWithValue("@openedAt", openedAtText);
        command.Parameters.AddWithValue("@startingCash", startingCash);

        var shiftId = Convert.ToInt32(command.ExecuteScalar());
        return new Shift
        {
            ShiftId = shiftId,
            UserId = userId,
            OpenedAt = openedAt,
            StartingCash = startingCash,
            Status = ShiftStatus.Open
        };
    }

    public static void UpdateOpenedAt(int shiftId, DateTime openedAt)
    {
        var openedAtText = openedAt.ToString("yyyy-MM-dd HH:mm:ss");

        using var connection = DbManager.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE Shifts
            SET OpenedAt = @openedAt
            WHERE ShiftID = @shiftId
            """;
        command.Parameters.AddWithValue("@openedAt", openedAtText);
        command.Parameters.AddWithValue("@shiftId", shiftId);
        command.ExecuteNonQuery();
    }

    public static void CloseShift(int shiftId, decimal endingCash)
    {
        using var connection = DbManager.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE Shifts
            SET ClosedAt = @closedAt, EndingCash = @endingCash, Status = 'Closed'
            WHERE ShiftID = @shiftId
            """;
        command.Parameters.AddWithValue("@closedAt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        command.Parameters.AddWithValue("@endingCash", endingCash);
        command.Parameters.AddWithValue("@shiftId", shiftId);
        command.ExecuteNonQuery();
    }

    private static Shift MapShift(SqliteDataReader reader) => new()
    {
        ShiftId = reader.GetInt32(0),
        UserId = reader.GetInt32(1),
        OpenedAt = DateTime.Parse(reader.GetString(2)),
        ClosedAt = reader.IsDBNull(3) ? null : DateTime.Parse(reader.GetString(3)),
        StartingCash = reader.GetDecimal(4),
        EndingCash = reader.IsDBNull(5) ? null : reader.GetDecimal(5),
        Status = Enum.Parse<ShiftStatus>(reader.GetString(6))
    };
}
