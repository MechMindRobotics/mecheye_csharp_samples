// With this sample, you can manage user sets, such as obtaining the names of all user
// sets, and saving parameter settings to the user set.
using System;
using MMind.Eye;

class ManageUserSets
{
    static void Main()
    {
        var scanner = new LineScanner();
        using (scanner)
        {
            if (!Utils.FindAndConnect(ref scanner))
                return;

            var userSetManager = scanner.UserSetManager();

            // Obtain the names of all user sets.
            var userSetNames = new MMind.Eye.VectorString();
            Utils.ShowError(userSetManager.GetAllUserSetNames(userSetNames));

            Console.Write("All user sets: ");
            for (int i = 0; i < userSetNames.Count; ++i)
                Console.Write(userSetNames[i] + "  ");
            Console.WriteLine();

            var currentUserSet = userSetManager.CurrentUserSet();

            // Obtain the name of the currently selected user set.
            Console.WriteLine("The current user set: {0}", currentUserSet.GetName());

            // Save all parameters to the current user set.
            Utils.ShowError(currentUserSet.SaveAllParametersToDevice(),
                "Save all parameters to the current user set.");

            scanner.Disconnect();
            Console.WriteLine("Disconnected from the line scanner successfully.");
        }
    }
}
