 
 
 
public class TowerMergeService
{
     
    public static bool CanMerge(TowerDataDto source, TowerDataDto destination)
    {
        return source != null && destination != null && source.grade == destination.grade;
    }

     
     
     
     
    public static bool TryMerge(TowerDataDto source, TowerDataDto destination, out TowerDataDto merged)
    {
        merged = null;
        if (!CanMerge(source, destination))
            return false;

        if (!TryGetNextGrade(source.grade, out TowerGrade nextGrade))
            return false;

        if (GameDataManager.Instance == null || !GameDataManager.Instance.TryGetRandomTower(nextGrade, out merged))
            return false;

        return true;
    }

     
    private static bool TryGetNextGrade(TowerGrade grade, out TowerGrade nextGrade)
    {
        if (grade >= TowerGrade.S)
        {
            nextGrade = grade;
            return false;
        }

        nextGrade = grade + 1;
        return true;
    }
}
