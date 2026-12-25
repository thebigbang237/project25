using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace Game.DevHooks
{
    /// <summary>Runs all EditMode tests from a menu item and writes the outcome to Logs/dev-tests.txt.</summary>
    public static class TestRunnerHook
    {
        private const string FilePath = "Logs/dev-tests.txt";

        [MenuItem("Project/Run Core Tests")]
        public static void Run()
        {
            Directory.CreateDirectory("Logs");
            File.WriteAllText(FilePath, "RUNNING " + DateTime.Now.ToString("HH:mm:ss") + "\n");

            var api = ScriptableObject.CreateInstance<TestRunnerApi>();
            api.RegisterCallbacks(new Callbacks());
            api.Execute(new ExecutionSettings(new Filter { testMode = TestMode.EditMode }));
        }

        private sealed class Callbacks : ICallbacks
        {
            public void RunStarted(ITestAdaptor testsToRun) { }
            public void TestStarted(ITestAdaptor test) { }
            public void TestFinished(ITestResultAdaptor result) { }

            public void RunFinished(ITestResultAdaptor result)
            {
                var sb = new StringBuilder();
                sb.AppendLine("FINISHED " + DateTime.Now.ToString("HH:mm:ss")
                    + " passed=" + result.PassCount
                    + " failed=" + result.FailCount
                    + " skipped=" + result.SkipCount
                    + " seconds=" + result.Duration.ToString("0.00"));
                Collect(result, sb);
                File.WriteAllText(FilePath, sb.ToString());
                Debug.Log("[Tests] passed=" + result.PassCount + " failed=" + result.FailCount);
            }

            private static void Collect(ITestResultAdaptor result, StringBuilder sb)
            {
                if (result.HasChildren)
                {
                    foreach (var child in result.Children) Collect(child, sb);
                    return;
                }

                if (result.TestStatus == TestStatus.Failed)
                {
                    sb.AppendLine("FAIL " + result.Test.FullName);
                    sb.AppendLine("  " + (result.Message ?? "").Replace("\n", "\n  "));
                }
                else
                {
                    sb.AppendLine(result.TestStatus.ToString().ToUpperInvariant() + " " + result.Test.Name);
                }
            }
        }
    }
}
