
using UnityEngine;

public class CharacterGenderChanger : MonoBehaviour
{
    [System.Serializable]
    public class BodyPart
    {
        public string partName;
        public MeshFilter malePartOnBones; // Объект части тела на скелете пацана
        public Mesh femaleMesh;            // Женский меш из FBX без костей
        
        [HideInInspector]
        public Mesh defaultMaleMesh;       // Запомнится автоматически при старте

        public void Init()
        {
            if (malePartOnBones != null)
                defaultMaleMesh = malePartOnBones.sharedMesh;
        }

        public void ApplyGender(bool isMale)
        {
            if (malePartOnBones == null) return;

            Mesh target = isMale ? defaultMaleMesh : femaleMesh;
            if (target != null)
                malePartOnBones.sharedMesh = target;
        }
    }

    [Header("Центральные части")]
    public BodyPart head = new BodyPart { partName = "Голова" };
    public BodyPart torso = new BodyPart { partName = "Туловище" };

    [Header("Левая рука")]
    public BodyPart leftUpperArm = new BodyPart { partName = "Левое плечо" };
    public BodyPart leftForearm = new BodyPart { partName = "Левое предплечье" };
    public BodyPart leftHand = new BodyPart { partName = "Левая ладонь" };

    [Header("Правая рука")]
    public BodyPart rightUpperArm = new BodyPart { partName = "Правое плечо" };
    public BodyPart rightForearm = new BodyPart { partName = "Правое предплечье" };
    public BodyPart rightHand = new BodyPart { partName = "Правая ладонь" };

    [Header("Левая нога")]
    public BodyPart leftThigh = new BodyPart { partName = "Левое бедро" };
    public BodyPart leftCalf = new BodyPart { partName = "Левая икра" };
    public BodyPart leftFoot = new BodyPart { partName = "Левая стопа" };

    [Header("Правая нога")]
    public BodyPart rightThigh = new BodyPart { partName = "Правое бедро" };
    public BodyPart rightCalf = new BodyPart { partName = "Правая икра" };
    public BodyPart rightFoot = new BodyPart { partName = "Правая стопа" };

    private BodyPart[] allParts;

    private void Awake()
    {
        allParts = new BodyPart[]
        {
            head, torso,
            leftUpperArm, leftForearm, leftHand,
            rightUpperArm, rightForearm, rightHand,
            leftThigh, leftCalf, leftFoot,
            rightThigh, rightCalf, rightFoot
        };

        foreach (var part in allParts)
            part.Init();
    }

    public void SetMale()
    {
        foreach (var part in allParts)
            part.ApplyGender(true);
    }

    public void SetFemale()
    {
        foreach (var part in allParts)
            part.ApplyGender(false);
    }
}

