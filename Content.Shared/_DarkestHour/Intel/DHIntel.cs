using Content.Shared._DarkestHour.Assault;
using Content.Shared.DoAfter;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._DarkestHour.Intel;

// Штабная разведка по образцу CMU/RMC: папки, диски, парольные терминалы. Очки командования — при сдаче
// на intel-компьютер или через переносной релей на метрополию (Империя / ОФСК). Код — DHIntelSystem.

/// <summary>Предмет разведки: сдаётся на intel-компьютер или homeworld-релей за очки командования.</summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class DHIntelItemComponent : Component
{
    /// <summary>Очки командования за сдачу (после чтения, если нужен <see cref="DHIntelReadableComponent"/>).</summary>
    [DataField, AutoNetworkedField]
    public int Points = 15;

    [DataField, AutoNetworkedField]
    public bool Submitted;

    /// <summary>Диски после расшифровки; папки/записки — после чтения.</summary>
    [DataField, AutoNetworkedField]
    public bool ReadyToSubmit;
}

/// <summary>Читаемый документ: do-after, затем подсказка (ключ диска / пароль терминала).</summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class DHIntelReadableComponent : Component
{
    [DataField, AutoNetworkedField]
    public TimeSpan Delay = TimeSpan.FromSeconds(3);

    [DataField, AutoNetworkedField]
    public bool IsRead;

    /// <summary>Ключ/пароль, который документ открывает (заполняется при MapInit связкой).</summary>
    [DataField, AutoNetworkedField]
    public string RevealedCode = string.Empty;

    [DataField, AutoNetworkedField]
    public LocId? Clue;

    /// <summary>true — после чтения предмет готов к сдаче.</summary>
    [DataField, AutoNetworkedField]
    public bool SubmitAfterRead = true;
}

/// <summary>Шифрованный диск: ключ с папки, расшифровка на SIGINT-терминале.</summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class DHIntelDiskComponent : Component
{
    [DataField, AutoNetworkedField]
    public string EncryptionKey = string.Empty;

    [DataField, AutoNetworkedField]
    public bool Decrypted;

    /// <summary>Пароль терминала, который диск открывает после расшифровки (опционально).</summary>
    [DataField, AutoNetworkedField]
    public string TerminalPassword = string.Empty;
}

/// <summary>Папка с документами (цветной спрайт).</summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class DHIntelFolderComponent : Component
{
    [DataField, AutoNetworkedField]
    public string ColorState = "folder";

    [DataField, AutoNetworkedField]
    public LocId ColorName = "dh-intel-color-white";
}

/// <summary>Intel-компьютер штаба: сдача предметов за очки.</summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class DHIntelComputerComponent : Component
{
    [DataField, AutoNetworkedField]
    public TimeSpan Delay = TimeSpan.FromSeconds(2);

    /// <summary>Если задано — принимать сдачу только этой стороны; иначе — по бойцу.</summary>
    [DataField, AutoNetworkedField]
    public DHAssaultFaction? Faction;
}

/// <summary>SIGINT: слот диска + ввод ключа.</summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class DHIntelDiskReaderComponent : Component
{
    [DataField, AutoNetworkedField]
    public string ContainerId = "dh_intel_disk";
}

/// <summary>Парольный data-терминал на поверхности: upload → очки.</summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class DHIntelDataTerminalComponent : Component
{
    [DataField, AutoNetworkedField]
    public string Password = string.Empty;

    [DataField, AutoNetworkedField]
    public int Points = 40;

    [DataField, AutoNetworkedField]
    public bool Completed;

    [DataField, AutoNetworkedField]
    public TimeSpan UploadDelay = TimeSpan.FromSeconds(8);
}

/// <summary>Кандидат: при старте раунда часть получает <see cref="DHIntelDataTerminalComponent"/>.</summary>
[RegisterComponent]
public sealed partial class DHIntelDataTerminalCandidateComponent : Component;

/// <summary>Переносной релей на метрополию (сложенный): Империя / ОФСК сдают intel с поля.</summary>
[RegisterComponent]
public sealed partial class DHHomeworldRelayFoldedComponent : Component
{
    [DataField(required: true)]
    public EntProtoId Deployed;

    [DataField]
    public TimeSpan DeployTime = TimeSpan.FromSeconds(6);
}

/// <summary>Развёрнутый homeworld-релей: сдача intel + связь с метрополией.</summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class DHHomeworldRelayComponent : Component
{
    [DataField(required: true), AutoNetworkedField]
    public EntProtoId Folded;

    [DataField(required: true), AutoNetworkedField]
    public DHAssaultFaction Faction;

    [DataField, AutoNetworkedField]
    public TimeSpan FoldTime = TimeSpan.FromSeconds(6);

    [DataField, AutoNetworkedField]
    public TimeSpan Delay = TimeSpan.FromSeconds(2);
}

[Serializable, NetSerializable]
public sealed partial class DHIntelReadDoAfterEvent : SimpleDoAfterEvent;

[Serializable, NetSerializable]
public sealed partial class DHIntelSubmitDoAfterEvent : SimpleDoAfterEvent;

[Serializable, NetSerializable]
public sealed partial class DHIntelUploadDoAfterEvent : SimpleDoAfterEvent;

[Serializable, NetSerializable]
public sealed partial class DHHomeworldRelayDeployDoAfterEvent : SimpleDoAfterEvent;

[Serializable, NetSerializable]
public sealed partial class DHHomeworldRelayFoldDoAfterEvent : SimpleDoAfterEvent;

[Serializable, NetSerializable]
public enum DHIntelPasswordUiKey : byte
{
    Key,
}

[Serializable, NetSerializable]
public sealed class DHIntelPasswordState(string prompt) : BoundUserInterfaceState
{
    public string Prompt = prompt;
}

[Serializable, NetSerializable]
public sealed class DHIntelPasswordMessage(string password) : BoundUserInterfaceMessage
{
    public string Password = password;
}
