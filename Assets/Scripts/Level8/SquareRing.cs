using UnityEngine;

public class SquareRing : MonoBehaviour
{
    [SerializeField] public GameObject[] walls;
    public float H;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Color targetColor = Color.HSVToRGB(H % 1.0f, 1, 1);
        if (walls != null)
        {
            foreach (GameObject wall in walls)
            {
                if (wall == null)
                {
                    continue;
                }
                Renderer r = wall.GetComponent<MeshRenderer>();
                if (r != null)
                {
                    r.material.color = targetColor;
                }
            }
        }
    }
}
