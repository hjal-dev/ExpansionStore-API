using Newtonsoft.Json.Linq;
using UnityEngine;

namespace ExpansionStore.CardArt
{
    public class PoseView
    {
        public const string PIECE = "piece";
        public const string GEAR = "gear";

        public float Yaw;
        public float Pitch;
        public float Roll;
        public float Zoom = 1f;
        public float X;
        public float Y;
        public JToken Lighting;
        public string Show = "";

        public static PoseView Read(JToken source)
        {
            PoseView view = new PoseView();
            view.Yaw = (float?)source["yaw"] ?? 0f;
            view.Pitch = (float?)source["pitch"] ?? 0f;
            view.Roll = (float?)source["roll"] ?? 0f;
            view.Zoom = Mathf.Clamp((float?)source["zoom"] ?? 1f, 0.02f, 50f);
            view.X = (float?)source["x"] ?? 0f;
            view.Y = (float?)source["y"] ?? 0f;
            view.Lighting = source["lighting"];
            view.Show = (string)source["show"] ?? "";
            return view;
        }

        public PoseView Copy()
        {
            return (PoseView)MemberwiseClone();
        }
    }
}
