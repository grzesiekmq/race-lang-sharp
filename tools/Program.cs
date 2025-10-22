
namespace Tools{

class Program
{
    static void Main(string[] args)
    {
            RgnPhysicsToRace.Generate("rgn.dll","csFiles", "../race-modules/RgnPhysics.race");

            VulkanCToRace.Generate();
        }
}
}