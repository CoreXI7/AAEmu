using AAEmu.Commons.Network;
using AAEmu.Game.Core.Network.Game;
using AAEmu.Game.Core.Packets.G2C;
using AAEmu.Game.Models.Game.Char;

namespace AAEmu.Game.Core.Packets.C2G;

public class CSListCharacterPacket() : GamePacket(CSOffsets.CSListCharacterPacket, 1)
{
    public override void Read(PacketStream stream)
    {
        var size = stream.ReadInt32(); // TODO max size 4096
        var data = stream.ReadBytes(); // TODO or string?

        Connection.SendPacket(new SCGetSlotCountPacket(0));
        Connection.SendPacket(
            new SCAccountInfoPacket(
                (int)Connection.Payment.Method,
                Connection.Payment.Location,
                Connection.Payment.StartTime,
                Connection.Payment.EndTime
            )
        );

        // the client can ask for the list on its own logout countdown, before the server's
        // LeaveTask (same 10 s delay) has saved the character, and LoadAccount() then read the old row (Lv1 instead of Lv9).
        // Wait a short, bounded time for a pending leave to finish its save before reading the database.
        WaitForPendingLeave(Connection.LeaveTask, TimeSpan.FromSeconds(5));

        Connection.LoadAccount();

        var characters = Connection.Characters.Values.ToArray();

        //            foreach (var character in characters)
        //            {
        //                Connection.SendPacket(
        //                    new SCResponseUIDataPacket(character.Id, character.Name, "character_option", character.GetOption("character_option"))
        //                );
        //                Connection.SendPacket(
        //                    new SCResponseUIDataPacket(character.Id, character.Name, "key_binding", character.GetOption("key_binding"))
        //                );
        //            }

        Connection.SendPacket(new SCRaceCongestionPacket());

        if (characters.Length == 0)
            Connection.SendPacket(new SCCharacterListPacket(true, characters));
        else
            for (var i = 0; i < characters.Length; i += 2)
            {
                var last = characters.Length - i <= 2;
                var temp = new Character[last ? characters.Length - i : 2];
                Array.Copy(characters, i, temp, 0, temp.Length);
                Connection.SendPacket(new SCCharacterListPacket(last, temp));
            }

        var houses = Connection.Houses.Values.ToArray();
        foreach (var house in houses)
            Connection.SendPacket(new SCLoginCharInfoHouse(house.OwnerId, house));
    }

    /// <summary>
    /// Waits a bounded time for a pending leave-world task to finish. A cancelled leave is ignored,
    /// any other failure of the task is logged; the character list is sent in all cases.
    /// </summary>
    /// <param name="pendingLeave">The connection's LeaveTask, can be null</param>
    /// <param name="timeout">Longest time to wait</param>
    /// <returns>False only if the task was still running when the timeout ran out</returns>
    public static bool WaitForPendingLeave(Task pendingLeave, TimeSpan timeout)
    {
        if (pendingLeave == null)
            return true;

        try
        {
            return pendingLeave.Wait(timeout);
        }
        catch (AggregateException ex) when (ex.InnerExceptions.All(e => e is OperationCanceledException))
        {
            // Leave was cancelled, nothing to wait for
            return true;
        }
        catch (AggregateException ex)
        {
            Logger.Error(ex, "Pending leave-world task failed before the character list was loaded");
            return true;
        }
    }
}
