#if UNITY_EDITOR
using System;

[Flags]
public enum StoryImportScope
{
    None = 0,
    Items = 1,
    Dialogues = 2,
    Pickups = 4,
    AllP0 = Items | Dialogues | Pickups
}

[Serializable]
public sealed class StoryImportDocument
{
    public int version = 1;
    public StoryItemImport[] items;
    public StorySceneImport[] scenes;
}

[Serializable]
public sealed class StorySpriteReference
{
    public string assetPath;
    public string spriteName;
}

[Serializable]
public sealed class StoryItemImport
{
    public string itemId;
    public string assetPath;
    public string displayName;
    public string description;
    public string category;
    public StorySpriteReference icon;

    public bool setIsCalendarRelic;
    public bool isCalendarRelic;
    public bool setTargetYear;
    public int targetYear;
    public bool setTargetMonth;
    public int targetMonth;
    public bool setTargetDay;
    public int targetDay;
}

[Serializable]
public sealed class StorySceneImport
{
    public string scenePath;
    public StoryInteractionImport[] interactions;
}

[Serializable]
public sealed class StoryInteractionImport
{
    public string objectId;
    public string hierarchyPath;
    public string componentType;
    public string displayName;
    public StoryDialogueLineImport[] dialogueEntries;
    public StoryDialogueChoiceImport[] dialogueChoices;
    public string[] availableStages;
    public string requiredFlag;
    public string forbiddenFlag;
    public string completedFlag;
    public string autoTriggerMode;
    public string autoCompletionGuardFlag;
    public string autoPresentationEventId;
    public StoryPickupImport pickup;
}

[Serializable]
public sealed class StoryDialogueLineImport
{
    public string speakerName;
    public string text;
    public StorySpriteReference portrait;
    public string presentationEventIdAfter;
}

[Serializable]
public sealed class StoryDialogueChoiceImport
{
    public string text;
    public StoryDialogueLineImport[] followUpLines;
    public string completion;
    public string resultFlag;
    public string resultRequiredFlag;
}

[Serializable]
public sealed class StoryPickupImport
{
    public string itemId;
    public string mode;
    public string directPrompt;
    public string inspectionPrompt;
    public string[] visibleStages;
    public string visibilityRequiredFlag;
    public string visibilityForbiddenFlag;
    public string[] pickupStages;
    public string pickupRequiredFlag;
    public string pickupForbiddenFlag;
    public string completedFlag;
}

public enum StoryImportSeverity
{
    Info,
    Warning,
    Error
}

public sealed class StoryImportMessage
{
    public StoryImportSeverity Severity;
    public string Text;

    public override string ToString()
    {
        return "[" + Severity + "] " + Text;
    }
}

public sealed class StoryImportReport
{
    public readonly System.Collections.Generic.List<StoryImportMessage>
        Messages = new System.Collections.Generic.List<StoryImportMessage>();

    public int SceneCount;
    public int ObjectCount;
    public int AssetCreateCount;
    public int AssetUpdateCount;

    public bool HasErrors => Messages.Exists(
        message => message.Severity == StoryImportSeverity.Error
    );

    public void Add(StoryImportSeverity severity, string text)
    {
        Messages.Add(new StoryImportMessage
        {
            Severity = severity,
            Text = text
        });
    }

    public override string ToString()
    {
        var builder = new System.Text.StringBuilder();
        builder.AppendLine(
            "Scenes: " + SceneCount +
            ", Objects: " + ObjectCount +
            ", Create Assets: " + AssetCreateCount +
            ", Update Assets: " + AssetUpdateCount
        );

        foreach (StoryImportMessage message in Messages)
        {
            builder.AppendLine(message.ToString());
        }

        return builder.ToString();
    }
}
#endif
