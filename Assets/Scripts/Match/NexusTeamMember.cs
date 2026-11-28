using UnityEngine;

[DisallowMultipleComponent]
public sealed class NexusTeamMember : MonoBehaviour
{
    [SerializeField] private int teamId;
    public int TeamId => teamId;

    public void SetTeam(int value)
    {
        teamId = value;
    }

    public static int ResolveTeam(GameObject target)
    {
        if (target == null) return -1;
        NexusTeamMember member = target.GetComponent<NexusTeamMember>();
        if (member == null) member = target.GetComponentInParent<NexusTeamMember>();
        if (member != null) return member.TeamId;
        return target.GetComponent<NexusPlayerHealth>() != null ||
               target.GetComponentInParent<NexusPlayerHealth>() != null ? 0 : -1;
    }
}
