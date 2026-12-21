
using UnityEngine;

public class JumpscareEventRelay : MonoBehaviour
{
    public JumpscareController jumpscareController;

    public void FinishJumpscare()
    {
        if (jumpscareController != null)
        {
            jumpscareController.FinishJumpscare();
        }
    }
}
