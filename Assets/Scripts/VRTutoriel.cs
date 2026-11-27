using Meta.XR.MRUtilityKit;
using UnityEngine;

public class VRTutoriel : MonoBehaviour
{
    public void ListarElementos()
    {
        var sala = MRUK.Instance.GetCurrentRoom();
        if (!sala) return;

        foreach (var item in sala.Anchors)
        {
            print(item.Label);
        }
    }

    public void CreateSurfaces()
    {
        // would've added shit if the professor allowed so.
    }
}
