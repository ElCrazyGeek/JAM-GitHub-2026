using UnityEngine;

public class TrafficLightTrigger : MonoBehaviour
{
    public LucesSemaforo targetLight;

    private void OnMouseDown()
    {
        if (targetLight != null)
        {
            targetLight.ToggleLight();
        }
    }
}