using UnityEngine;

public class Respawner : MonoBehaviour
{
    public GameObject rig;
    public Vector3 respawnPoint;
    public float respawnHeight;
    public AudioSource fallAudio;

    public UnityEngine.UI.Image panel;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        rig.transform.position = respawnPoint;
    }

    // Update is called once per frame
    void Update()
    {
        float fallProgress = panel.color.a + (Mathf.Clamp01(rig.transform.position.y / (respawnHeight * 0.9f)) - panel.color.a) * 0.1f;

        panel.color = new Color(panel.color.r, panel.color.g, panel.color.b, fallProgress);
        if(fallAudio != null)
        {
            fallAudio.volume = fallProgress;
        }

        if (rig.transform.position.y < respawnHeight)
        {
            rig.transform.position = respawnPoint;
        }
    }
}
