internal static class StoryStageHierarchy
{
    internal static bool TryResolve(string groupName, out StoryStage stage)
    {
        switch (groupName)
        {
            case "Present_Initial": stage = StoryStage.HomePresentInitial; return true;
            case "Past_2015": stage = StoryStage.HomePast2015; return true;
            case "Present_After2015": stage = StoryStage.HomePresentAfter2015; return true;
            case "Dorm_Future": stage = StoryStage.DormFuture; return true;
            case "Present_AfterDorm": stage = StoryStage.HomePresentAfterDorm; return true;
            case "Past_2014": stage = StoryStage.HomePast2014; return true;
            case "Present_After2014": stage = StoryStage.HomePresentAfter2014; return true;
            case "Ending": stage = StoryStage.Ending; return true;
            default: stage = default; return false;
        }
    }
}
