using Chat.Api.Constants;
using Chat.Api.DTOs;
using Chat.Api.Entities;
using Chat.Api.Exceptions;
using Chat.Api.Extentions;
using Chat.Api.Helpers;
using Chat.Api.Models.UserModels;
using Chat.Api.Repositories.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace Chat.Api.Managers;

public class UserManager(
    IUnitOfWork unitOfWork, 
    JwtManager jwtManager,
    MemoryCacheManager memoryCacheManager)
{
    private const string Key = "users";
    public async Task<List<UserDto>> GetAllUsers()
    {
        var dtos = memoryCacheManager.GetDtos(Key);
        if (dtos is not null)
        {
            return (List<UserDto>)dtos;
        }
        var users = await unitOfWork.UserRepository.GetAllUsers();
        memoryCacheManager.AddOrUpdateDtos(Key, users.ParseUserDtos());
        return users.ParseUserDtos();
    }
    public async Task<UserDto> GetUserById(Guid id)
    {
        var dtos = memoryCacheManager.GetDtos(Key);
        if (dtos is not null)
        {
            List<UserDto> users = (List<UserDto>)dtos;
            var userDto = users.FirstOrDefault(u => u.Id == id);
            if (userDto is not null)
                return userDto;
            // keshda yo'q bo'lsa (masalan, yangi ro'yxatdan o'tgan user) — bazadan qidiramiz
        }
        var user = await unitOfWork.UserRepository.GetUserById(id);
        if (user is null)
            throw new UserNotFoundException();
        
        memoryCacheManager.AddOrUpdateDtos(Key,  (await unitOfWork.UserRepository.GetAllUsers()).ParseUserDtos());
        return user.ParseUserToDto();
    }
    public async Task<UserDto> GetUserByUsername(string username)
    {
        var user = await unitOfWork.UserRepository.GetUserByUsername(username)!;
        if (user is null)
            throw new UserNotFoundException();
        memoryCacheManager.AddOrUpdateDtos(
            Key,
            (await unitOfWork.UserRepository.GetAllUsers()).ParseUserDtos()
        );
        return user.ParseUserToDto();
    }
    public async Task<string> Register(CreateUserModel model)
    {
        await CheckForExist(model.Username);


        var user = new User()
        {
            FirsName = model.FirsName,
            LastName = model.LastName,
            Username = model.Username,
            Age = model.Age,
            Gender = GetGender(model.Gender)
        };

        if (user.Username == "admin-admin")
        {
            user.Role = UserConstants.Admin;
        }

        var passworHash = new PasswordHasher<User>().HashPassword(user, model.Password);
        user.PasswrodHash = passworHash;
        await unitOfWork.UserRepository.AddUser(user);
        return "Register successfully";

    }
    public async Task<string> Login(LoginModel model)
    {
        var user = await unitOfWork.UserRepository.GetUserByUsername(model.Username)!;
        if (user is null)
            throw new Exception("Username is invalid");
        var result = new PasswordHasher<User>().VerifyHashedPassword(user, user.PasswrodHash, model.Passwor);
        if (result == PasswordVerificationResult.Failed)
            throw new Exception("Invalid password");

        if (string.IsNullOrEmpty(user.Role))
        {
            user.Role = UserConstants.User;
            await unitOfWork.UserRepository.UpdateUser(user);
        }
        
        var token = jwtManager.GenerateToken(user);
        return token; 
    }
    public async Task<byte[]> AddOrUpdatePhoto(Guid userId, IFormFile file)
    {
        var user = await unitOfWork.UserRepository.GetUserById(userId);

        StaticHelper.IsPhoto(file);
        var data = StaticHelper.PhotoFileToArray(file);

        user.ProfilePhotoData = data;
        await unitOfWork.UserRepository.UpdateUser(user);
        memoryCacheManager.AddOrUpdateDtos(
            Key,
            (await unitOfWork.UserRepository.GetAllUsers()).ParseUserDtos()
        );
        return data;
    }
    public async Task UpdateBio(Guid userId, string bio)
    {
        var user = await unitOfWork.UserRepository.GetUserById(userId);
        user.Bio = bio;
        await unitOfWork.UserRepository.UpdateUser(user);
        memoryCacheManager.AddOrUpdateDtos(
            Key,
            (await unitOfWork.UserRepository.GetAllUsers()).ParseUserDtos()
        );
    }
    public async Task<UserDto> UpdateUserGeneralInfo(Guid id, UpdateUserGeneralInfo generalInfo)
    {
        var user = await unitOfWork.UserRepository.GetUserById(id);
        bool check = false;
        if (!string.IsNullOrEmpty(generalInfo.LastName))
        {
            user.LastName = generalInfo.LastName;
            check = true;
        }
        if (!string.IsNullOrEmpty(generalInfo.FirsName))
        {
            user.FirsName = generalInfo.FirsName;
            check = true;
        }
        if (!string.IsNullOrEmpty(generalInfo.Age))
        {
            byte age;
            try
            {
                age = byte.Parse(generalInfo.Age);
                user.Age = age;
                check = true;
            }
            catch (Exception e)
            {
                throw new Exception("Age must be number");
            }
        }

        if (check)
        {
            await unitOfWork.UserRepository.UpdateUser(user);
            memoryCacheManager.AddOrUpdateDtos(
                Key,
                (await unitOfWork.UserRepository.GetAllUsers()).ParseUserDtos()
                );
        }
        return user.ParseUserToDto();
    }
    public async Task<UserDto> UpdateUsername(Guid id, UpdateUsernameModel model)
    {
        var user = await unitOfWork.UserRepository.GetUserById(id);
        await CheckForExist(model.Username);
        user.Username = model.Username;
        await unitOfWork.UserRepository.UpdateUser(user);
        memoryCacheManager.AddOrUpdateDtos(
            Key,
            (await unitOfWork.UserRepository.GetAllUsers()).ParseUserDtos()
        );
        return user.ParseUserToDto();
    }

    private async Task CheckForExist(string username)
    {
        var user = await unitOfWork.UserRepository.GetUserByUsername(username)!;
        if (user is not null)
            throw new UserExistException();
    }
    private string GetGender(string gender)
    {
        if (gender is null) return UserConstants.Male;
        return gender.ToUpper() == UserConstants.Female ? UserConstants.Female : UserConstants.Male;
    }
}
