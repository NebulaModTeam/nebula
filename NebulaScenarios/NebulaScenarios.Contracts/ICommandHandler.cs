#region

using System.Collections.Generic;

#endregion

namespace NebulaScenarios.Contracts;

public interface ICommandHandler
{
    Status Handle(GetStatus command);
    Done Handle(HostNewGame command);
    Done Handle(JoinGame command);
    Done Handle(StartGame command);
    Done Handle(LeaveGame command);
    Snapshot Handle(GetSnapshot command);
    Done Handle(SendBarrier command);
    int Handle(GetBarrier command);
    List<string> Handle(TakeErrors command);
    Done Handle(Quit command);
}
