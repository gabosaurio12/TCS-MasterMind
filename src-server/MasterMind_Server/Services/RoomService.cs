using log4net;
using MasterMind_Server.Contracts;
using MasterMind_Server.Exceptions;
using MasterMind_Server.Repositories;
using MasterMind_Server.Services.EmailHelpers;
using MasterMind_Server.Services.ErrorHelpers;
using System;
using System.Collections.Generic;
using System.Data.Entity.Core;
using System.Data.Entity.Infrastructure;
using System.ServiceModel;

namespace MasterMind_Server.Services
{
    internal class RoomService : IRoomService
    {
        private static readonly ILog logger = LogManager.GetLogger(typeof(RoomService));
        private readonly RoomRepository roomRepository = new RoomRepository();

        public List<Room> GetPublicRooms()
        {
            try
            {
                return roomRepository.GetPublicRooms();
            }
            catch (EntityException ex)
            {
                logger.Error(ex);
                throw BuildDatabaseFault(ex);
            }
            catch (DbUpdateException ex)
            {
                logger.Error(ex);
                throw BuildDatabaseFault(ex);
            }
            catch (InvalidOperationException ex) when (DbFaultClassifier.IsCatalogError(ex))
            {
                logger.Error(ex);
                throw BuildDatabaseFault(ex);
            }
        }

        public RoomCreationResult CreateRoom(Room room)
        {
            RequireNotNull(room, nameof(room));
            try
            {
                return roomRepository.CreateRoom(room);
            }
            catch (EntityException ex)
            {
                logger.Error(ex);
                throw BuildDatabaseFault(ex);
            }
            catch (DbUpdateException ex)
            {
                logger.Error(ex);
                throw BuildDatabaseFault(ex);
            }
            catch (InvalidOperationException ex) when (DbFaultClassifier.IsCatalogError(ex))
            {
                logger.Error(ex);
                throw BuildDatabaseFault(ex);
            }
        }

        public string JoinRoom(Room room, string username)
        {
            RequireNotNull(room, nameof(room));
            RequireNotNull(username, nameof(username));
            try
            {
                return roomRepository.JoinRoom(room, username);
            }
            catch (EntityException ex)
            {
                logger.Error(ex);
                throw BuildDatabaseFault(ex);
            }
            catch (DbUpdateException ex)
            {
                logger.Error(ex);
                throw BuildDatabaseFault(ex);
            }
        }

        public string JoinRoomWithCode(Room room, string username, string code)
        {
            RequireNotNull(room, nameof(room));
            RequireNotNull(username, nameof(username));
            RequireNotNull(code, nameof(code));
            try
            {
                return roomRepository.JoinRoomWithCode(room, username, code);
            }
            catch (EntityException ex)
            {
                logger.Error(ex);
                throw BuildDatabaseFault(ex);
            }
            catch (DbUpdateException ex)
            {
                logger.Error(ex);
                throw BuildDatabaseFault(ex);
            }
        }

        public Room GetRoomByName(string roomName)
        {
            RequireNotNull(roomName, nameof(roomName));
            try
            {
                return roomRepository.GetRoomByName(roomName);
            }
            catch (EntityException ex)
            {
                logger.Error(ex);
                throw BuildDatabaseFault(ex);
            }
            catch (DbUpdateException ex)
            {
                logger.Error(ex);
                throw BuildDatabaseFault(ex);
            }
        }

        public Room GetRoomById(int roomId)
        {
            try
            {
                return roomRepository.GetRoomById(roomId);
            }
            catch (EntityException ex)
            {
                logger.Error(ex);
                throw BuildDatabaseFault(ex);
            }
            catch (DbUpdateException ex)
            {
                logger.Error(ex);
                throw BuildDatabaseFault(ex);
            }
        }

        public Room GetRoomByCode(string code)
        {
            RequireNotNull(code, nameof(code));
            try
            {
                return roomRepository.GetRoomByCode(code);
            }
            catch (EntityException ex)
            {
                logger.Error(ex);
                throw BuildDatabaseFault(ex);
            }
            catch (DbUpdateException ex)
            {
                logger.Error(ex);
                throw BuildDatabaseFault(ex);
            }
        }

        public void InviteFriendToRoom(int roomId, string inviterUsername, string friendUsername)
        {
            RequireNotNull(inviterUsername, nameof(inviterUsername));
            RequireNotNull(friendUsername, nameof(friendUsername));
            try
            {
                var invitation = roomRepository.GetRoomInvitation(roomId, inviterUsername, friendUsername);
                EmailSender.Send(
                    invitation.FriendEmail,
                    InvitationEmailBuilder.Build(invitation));
            }
            catch (InvalidOperationException ex)
            {
                logger.Warn(ex);
                throw BuildFault(ex.Message);
            }
            catch (EntityException ex)
            {
                logger.Error(ex);
                throw BuildDatabaseFault(ex);
            }
        }

        private static void RequireNotNull(object argument, string paramName)
        {
            if (argument == null)
            {
                throw new ArgumentNullException(paramName);
            }
        }

        private static FaultException<ErrorMessage> BuildDatabaseFault(Exception ex)
        {
            return BuildFault(DbFaultClassifier.Classify(ex).ToString());
        }

        private static FaultException<ErrorMessage> BuildFault(string message)
        {
            return new FaultException<ErrorMessage>(new ErrorMessage { Message = message });
        }
    }
}
