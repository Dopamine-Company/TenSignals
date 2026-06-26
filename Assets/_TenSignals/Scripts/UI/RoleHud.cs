using UnityEngine;

namespace TenSignals
{
    /// <summary>M2 임시 HUD (IMGUI). 이 클라의 역할/팀 표시.</summary>
    public class RoleHud : MonoBehaviour
    {
        void OnGUI()
        {
            GUILayout.BeginArea(new Rect(10, 240, 240, 80), GUI.skin.box);

            var local = PlayerRole_Net.Local;
            if (local == null)
            {
                GUILayout.Label("Role: (no player object)");
            }
            else
            {
                GUILayout.Label($"My Role: {local.Role.Value}");
                GUILayout.Label($"My Team: {local.TeamId.Value}");
            }

            GUILayout.EndArea();
        }
    }
}
