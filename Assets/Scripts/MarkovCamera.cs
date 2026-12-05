using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class MarkovCamera : MonoBehaviour
{
    [Header("References")]
    public Camera cam;
    public MCTranslateToMap mCTranslate;
    public TMP_InputField speedField;
    public float speed = 1f; 
    public bool canPan = false;
    public float minX;
    public float maxX;

    void Update() {
        if (!canPan) return;
        float x = transform.position.x;

        if (Keyboard.current.aKey.isPressed) x -= speed * Time.deltaTime;
        if (Keyboard.current.dKey.isPressed) x += speed * Time.deltaTime;

        if (Mouse.current.rightButton.isPressed) {
            var deltaPx = Mouse.current.delta.ReadValue().x;
            var unitPerPixel = (2 * cam.orthographicSize) / Screen.height;
            x -= deltaPx * unitPerPixel;
        }
        x = Mathf.Clamp(x, minX, maxX);
        transform.position = new Vector3(x, transform.position.y, transform.position.z);
    }

    public void UpdateLimits(float min, float max) { minX = min; maxX = max; }

    public void ChangeSpeed(string value) {
        float v = float.TryParse(value, out float speed) ? speed : 1f;
        if (v <= 0f)
        {
            StopAllCoroutines();
            StartCoroutine(mCTranslate.AlertText("Speed cannot be 0 or lower"));
        }
        this.speed = v <= 0f ? 1f : v;
        speedField.SetTextWithoutNotify(speed.ToString());
    }
}
