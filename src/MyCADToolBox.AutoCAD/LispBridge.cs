using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Runtime;

[assembly: CommandClass(typeof(MyCADToolBox.AutoCAD.LispBridge))]

namespace MyCADToolBox.AutoCAD
{
    public static class LispBridge
    {
        // Only generated tickets are interpolated. CAD obtains paths and command names as typed values.
        internal static string LoadExpression(string ticket) =>
            "( (lambda (file / result) (if file (progn " +
            "(setq result (vl-catch-all-apply 'load (list file))) " +
            "(if (vl-catch-all-error-p result) " +
            $"(MCTB_RECEIPT \"{ticket}\" \"fail\" (vl-catch-all-error-message result)) " +
            $"(MCTB_RECEIPT \"{ticket}\" \"ok\" \"\")))) (princ)) (MCTB_INPUT \"{ticket}\"))";

        internal static string RunExpression(string ticket) =>
            $"((lambda (name / fn) (if name (progn (setq fn (read (strcat \"C:\" name))) " +
            $"(if (eval fn) (apply fn nil) (command name)))) (princ)) (MCTB_INPUT \"{ticket}\"))";

        [LispFunction("MCTB_INPUT")]
        public static object Input(ResultBuffer args)
        {
            var values = args?.AsArray();
            return values?.Length == 1 && values[0].Value is string ticket ? Plugin.Runtime?.Take(ticket) : null;
        }

        [LispFunction("MCTB_RECEIPT")]
        public static object Report(ResultBuffer args)
        {
            var values = args?.AsArray();
            if (values?.Length == 3 && values[0].Value is string ticket && values[1].Value is string state
                && values[2].Value is string error && (state == "ok" || state == "fail"))
                Plugin.Runtime?.Receipt(ticket, state == "ok", error);
            return null;
        }
    }
}
