using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Autodesk.Revit.DB;

namespace VSolution
{
    public class DeleteWarningSuper : IFailuresPreprocessor
    {
        public FailureProcessingResult PreprocessFailures(FailuresAccessor failuresAccessor)
        {
            IList<FailureMessageAccessor> failList = failuresAccessor.GetFailureMessages();
            //if (failList.Count > 0)
            if (failList.Any())
            {
                foreach (FailureMessageAccessor failure in failList)
                {
                    FailureSeverity s = failure.GetSeverity();
                    if (s == FailureSeverity.Warning)
                    {
                        failuresAccessor.DeleteWarning(failure);
                    }
                    else if (s == FailureSeverity.Error)
                    {
                        failuresAccessor.ResolveFailure(failure);
                    }
                }

                return FailureProcessingResult.ProceedWithCommit;
            }
            else
            {
                return  FailureProcessingResult.Continue;
            }
        }
    }

    // interface này sẽ khởi động trong hàm OnStartup() và bắt tất cả lỗi
    // hạn chế là sẽ phải giải quyết được Warning thì mởi qua đc interface này
    // nếu không giải quyết đc warning thì sẽ bị lặp lại.
    // Sử dụng 2 câu lệnh sau để đăng kí trong OnStartup()
    //AutoDeleteWaringOnStartup autoDeleteWaring = new AutoDeleteWaringOnStartup();
    //Application.RegisterFailuresProcessor(autoDeleteWaring);
    public class AutoDeleteWaringOnStartup : IFailuresProcessor
    {
        public void Dismiss(Document document)
        {
            // This method is being called in case of exception or document destruction to 
            // dismiss any possible pending failure UI that may have left on the screen
        }

        public FailureProcessingResult ProcessFailures(FailuresAccessor failuresAccessor)
        {
            IList<FailureMessageAccessor> failList = new List<FailureMessageAccessor>();
            // Inside event handler, get all warnings
            failList = failuresAccessor.GetFailureMessages();
            if (failList.Any())
            {
                foreach (FailureMessageAccessor failure in failList)
                {
                    FailureSeverity s = failure.GetSeverity();
                    if (s == FailureSeverity.Warning)
                    {
                        failuresAccessor.DeleteWarning(failure);
                    }
                    else if (s == FailureSeverity.Error)
                    {
                        failuresAccessor.ResolveFailure(failure);
                    }
                }
                return FailureProcessingResult.ProceedWithCommit;
            }
            else
            {
                return FailureProcessingResult.Continue;
            }
        }
    }
}
