using MasterMind_Server.Contracts;
using MasterMind_Server.Repositories.Enums;
using MasterMind_Server.Services;

namespace MasterMind_Server.Tests.TestSupport
{
    internal static class MatchTestRoom
    {
        public static Room BuildRoom(string playerOneUsername, string gamemode, string difficulty)
        {
            return new Room
            {
                Name = TestDataFactory.CreateUniqueRoomName(),
                Gamemode = gamemode,
                Difficulty = difficulty,
                PlayerOneUsername = playerOneUsername,
                RoomPrivacy = TestDataFactory.PublicPrivacy
            };
        }

        public static Room CreateReadyRoom(Room newRoom, string secondUsername)
        {
            var roomService = new RoomService();
            var created = roomService.CreateRoom(newRoom).Room;
            roomService.JoinRoom(newRoom, secondUsername);
            SetReady(created.RoomId, newRoom.PlayerOneUsername, true);
            SetReady(created.RoomId, secondUsername, false);
            return created;
        }

        public static void SetReady(int roomId, string username, bool isPlayerOne)
        {
            new LobbyService().ChangePlayerStatus(new PlayerStatus
            {
                RoomId = roomId,
                Username = username,
                Status = PlayerPossibleStatus.Ready.ToString(),
                IsPlayerOne = isPlayerOne
            });
        }

        public static CodeTry BuildCorrectTry(int roomId)
        {
            return new CodeTry { Code = TestDatabase.GetSecretCode(roomId) };
        }

        public static CodeTry BuildWrongTry(int roomId)
        {
            var code = TestDatabase.GetSecretCode(roomId);
            code[0] = code[0] == Colours.Blue.ToString() ? Colours.Red.ToString() : Colours.Blue.ToString();
            return new CodeTry { Code = code };
        }
    }
}
