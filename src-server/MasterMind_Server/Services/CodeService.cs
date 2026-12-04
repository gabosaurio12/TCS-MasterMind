using log4net;
using MasterMind_Server.Contracts;
using MasterMind_Server.Exceptions;
using MasterMind_Server.Repositories;
using MasterMind_Server.Services.EmailHelpers;
using MasterMind_Server.Services.ErrorHelpers;
using System;
using System.Data.Entity.Core;
using System.Net.Mail;
using System.ServiceModel;
using System.Threading.Tasks;

namespace MasterMind_Server.Services
{
    internal class CodeService : ICodeService
    {
        private readonly static ILog logger = LogManager.GetLogger(typeof(CodeService));
        private const string CodeCouldNotBeEmailedMessage = "The verification code could not be emailed.";

        public bool AuthVerificationCode(string username, string code)
        {
            try
            {
                var authResult = VerificationCodeRepository.AuthVerificationCode(username, code);
                return authResult;
            }
            catch (InvalidOperationException ex)
            {
                logger.Warn(ex);
                throw new FaultException<ErrorMessage>(new ErrorMessage { Message = ex.Message });
            }
            catch (EntityException ex)
            {
                logger.Error(ex);
                throw BuildFault(DbFaultClassifier.Classify(ex));
            }
            
        }

        public void SendVerificationCode(int playerId)
        {
            try
            {
                string code = VerificationCodeRepository.CreateVerificationCode(playerId);
                string email = new PlayerRepository().GetPlayerById(playerId).email;

                if (!String.IsNullOrWhiteSpace(email))
                {
                    SendCodeEmailInBackground(email, code);
                }
            }
            catch (EntityException ex)
            {
                logger.Error(ex);
                throw BuildFault(DbFaultClassifier.Classify(ex));
            }
        }

        private static void SendCodeEmailInBackground(string email, string code)
        {
            Task.Run(() => SendCodeEmail(email, code));
        }

        private static void SendCodeEmail(string email, string code)
        {
            try
            {
                EmailSender.Send(email, VerificationEmailBuilder.Build(code, email));
            }
            catch (FaultException<ErrorMessage> ex)
            {
                logger.Warn(CodeCouldNotBeEmailedMessage, ex);
            }
            catch (SmtpException ex)
            {
                logger.Warn(CodeCouldNotBeEmailedMessage, ex);
            }
            catch (FormatException ex)
            {
                logger.Warn(CodeCouldNotBeEmailedMessage, ex);
            }
            catch (InvalidOperationException ex)
            {
                logger.Warn(CodeCouldNotBeEmailedMessage, ex);
            }
        }

        private static FaultException<ErrorMessage> BuildFault(ErrorMessages reason)
        {
            return new FaultException<ErrorMessage>(new ErrorMessage { Message = reason.ToString() });
        }
    }
}
