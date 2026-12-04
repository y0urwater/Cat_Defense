using UnityEngine;

public class TrackPath : MonoBehaviour
{
    [SerializeField] private Transform[] waypoints;

    public int WaypointCount => waypoints != null ? waypoints.Length : 0;
    public Transform firstWaypoint => waypoints[0];

     
    public Vector3 GetWaypointPosition(int index)
    {
         
        if (index < 0 || index >= WaypointCount)
            return Vector3.zero;

        return waypoints[index].position;
    }

     
    public int GetNextIndex(int currentIndex)
    {
         
        int nextIndex = (currentIndex + 1) % WaypointCount;
        return nextIndex;
    }
}