using System;
using System.IO;
using UnityEditor;
using UnityEditor.Compilation;

namespace Game.DevHooks
{
    /// <summary>
    /// Writes script compilation results to Logs/dev-compile.txt so tooling outside the editor can read them.
    /// Lives in its own assembly with no game references, so it keeps working when game code fails to compile.
    /// </summary>
    [InitializeOnLoad]
    public static class CompileLog
    {
        private const string FilePath = "Logs/dev-compile.txt";

        static CompileLog()
        {
            CompilationPipeline.compilationStarted += OnStarted;
            CompilationPipeline.assemblyCompilationFinished += OnAssemblyFinished;
            CompilationPipeline.compilationFinished += OnFinished;
            Append("DOMAIN RELOADED " + Stamp());
        }

        private static void OnStarted(object context)
        {
            Write("STARTED " + Stamp() + "\n");
        }

        private static void OnAssemblyFinished(string assemblyPath, CompilerMessage[] messages)
        {
            int errors = 0;
            foreach (var m in messages)
            {
                if (m.type != CompilerMessageType.Error) continue;
                errors++;
                Append("ERROR " + m.file + "(" + m.line + "): " + m.message);
            }
            Append("ASSEMBLY " + Path.GetFileName(assemblyPath) + " errors=" + errors);
        }

        private static void OnFinished(object context)
        {
            Append("FINISHED " + Stamp());
        }

        private static string Stamp()
        {
            return DateTime.Now.ToString("HH:mm:ss");
        }

        private static void Write(string text)
        {
            try { Directory.CreateDirectory("Logs"); File.WriteAllText(FilePath, text); } catch (Exception) { }
        }

        private static void Append(string line)
        {
            try { Directory.CreateDirectory("Logs"); File.AppendAllText(FilePath, line + "\n"); } catch (Exception) { }
        }
    }
}
