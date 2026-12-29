using Main.Gameplay.Player;
using UnityEngine;

public partial class Overlay
{
    float dashPressedAt;
    bool trackingDash;

    void ResumeSprint()
    {
        if (Time.timeScale <= 0 || !map || !map.playerReference)
        {
            trackingDash = false;
            return;
        }
        var player = map.playerReference.CurrentFormEntity;
        var pc = player ? player.PlatformerController : null;
        var input = pc && pc.isActiveAndEnabled ? pc.inputHandler : null;
        var button = input ? input.InputActions?.m_Gameplay_Dash : null;
        if (button == null || !button.enabled || !button.IsPressed())
        {
            trackingDash = false;
            return;
        }

        // Give every new press to the native dash handler first. Track the hold
        // through air and dash states, so landing does not start another delay.
        if (!trackingDash || button.WasPressedThisFrame())
        {
            trackingDash = true;
            dashPressedAt = Time.unscaledTime;
            return;
        }
        float age = Time.unscaledTime - dashPressedAt;
        if (age < .16f || (age < .32f && input.Dash != null && input.Dash.IsActive)) return;
        if (!pc.IsGrounded || pc.IsInWater || !pc.fsm || pc.fsm.CurrentStateName != "RunState") return;
        var dash = pc.dash;
        if (!dash || !dash.IsUnlocked) return;
        if (!dash.SprintRun) dash.SprintRun = true;
        if (pc.SprintState != PlayerPlatformerController.SprintStates.DashSprint)
            pc.SetSprintState(PlayerPlatformerController.SprintStates.DashSprint);
    }
}
