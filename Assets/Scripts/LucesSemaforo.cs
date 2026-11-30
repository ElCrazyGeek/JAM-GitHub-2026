using System.Collections;
using UnityEngine;

public class LucesSemaforo : MonoBehaviour
{
    public enum LightState { Green, Yellow, Red }
    public LightState currentState = LightState.Red;

    [Header("Luces del Poste (Spot Lights)")]
    public Light greenBulb;
    public Light yellowBulb;
    public Light redBulb;

    [Header("Línea Interactiva en el Suelo")]
    public Renderer roadLineRenderer;

    [Header("Duración del Preventivo")]
    public float yellowDuration = 1.5f;

    private Coroutine transitionCoroutine;

    private void Start()
    {
        UpdateVisuals();
    }

    public void ToggleLight()
    {
        // Si ya está cambiando a rojo (en amarillo), ignorar clics extra para no cancelar el temporizador
        if (currentState == LightState.Yellow)
            return;

        if (transitionCoroutine != null)
        {
            StopCoroutine(transitionCoroutine);
            transitionCoroutine = null;
        }

        if (currentState == LightState.Green)
        {
            transitionCoroutine = StartCoroutine(GreenToRedRoutine());
        }
        else if (currentState == LightState.Red)
        {
            currentState = LightState.Green;
            UpdateVisuals();
        }
    }

    private IEnumerator GreenToRedRoutine()
    {
        currentState = LightState.Yellow;
        UpdateVisuals();

        yield return new WaitForSeconds(yellowDuration);

        currentState = LightState.Red;
        UpdateVisuals();
        transitionCoroutine = null;
    }

    public bool CanPass(bool ignoreYellow)
    {
        if (currentState == LightState.Green) return true;
        if (currentState == LightState.Yellow && ignoreYellow) return true;
        return false;
    }

    private void UpdateVisuals()
    {
        if (greenBulb != null) greenBulb.enabled = (currentState == LightState.Green);
        if (yellowBulb != null) yellowBulb.enabled = (currentState == LightState.Yellow);
        if (redBulb != null) redBulb.enabled = (currentState == LightState.Red);

        if (roadLineRenderer != null)
        {
            Color lineColor = currentState == LightState.Green ? Color.green :
                              currentState == LightState.Yellow ? Color.yellow : Color.red;
            roadLineRenderer.material.color = lineColor;
        }
    }
}