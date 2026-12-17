-- 1. Users Table
CREATE TABLE IF NOT EXISTS `Users` (
    `Id` INT AUTO_INCREMENT PRIMARY KEY,
    `FullName` VARCHAR(150) NOT NULL,
    `Email` VARCHAR(150) NOT NULL DEFAULT '',
    `Phone` VARCHAR(20) NULL,
    `PasswordHash` VARCHAR(255) NOT NULL,
    `IsVerify` TINYINT(1) NOT NULL DEFAULT 0,
    `OtpCode` VARCHAR(10) NULL,
    `OtpExpiryTime` DATETIME NULL,
    `SecurityStamp` VARCHAR(100) NULL,
    `CreatedAt` DATETIME DEFAULT CURRENT_TIMESTAMP
);

-- 2. Get User By Email or Phone
DROP PROCEDURE IF EXISTS `sp_GetUserByEmailOrPhone`;
DELIMITER $$
CREATE PROCEDURE `sp_GetUserByEmailOrPhone`(
    IN p_EmailOrPhone VARCHAR(150)
)
BEGIN
    SELECT * FROM `Users`
    WHERE `Email` = p_EmailOrPhone OR `Phone` = p_EmailOrPhone
    LIMIT 1;
END $$
DELIMITER ;

-- 3. Register New User
DROP PROCEDURE IF EXISTS `sp_RegisterUser`;
DELIMITER $$
CREATE PROCEDURE `sp_RegisterUser`(
    IN p_FullName VARCHAR(150),
    IN p_Email VARCHAR(150),
    IN p_Phone VARCHAR(20),
    IN p_PasswordHash VARCHAR(255),
    IN p_OtpCode VARCHAR(10),
    IN p_OtpExpiryTime DATETIME
)
BEGIN
    INSERT INTO `Users` (`FullName`, `Email`, `Phone`, `PasswordHash`, `IsVerify`, `OtpCode`, `OtpExpiryTime`)
    VALUES (p_FullName, p_Email, p_Phone, p_PasswordHash, 0, p_OtpCode, p_OtpExpiryTime);

    SELECT LAST_INSERT_ID() AS NewId;
END $$
DELIMITER ;

-- 4. Update Unverified User OTP (Re-register case)
DROP PROCEDURE IF EXISTS `sp_UpdateUnverifiedUserOtp`;
DELIMITER $$
CREATE PROCEDURE `sp_UpdateUnverifiedUserOtp`(
    IN p_Id INT,
    IN p_FullName VARCHAR(150),
    IN p_PasswordHash VARCHAR(255),
    IN p_OtpCode VARCHAR(10),
    IN p_OtpExpiryTime DATETIME
)
BEGIN
    UPDATE `Users`
    SET `FullName` = p_FullName,
        `PasswordHash` = p_PasswordHash,
        `OtpCode` = p_OtpCode,
        `OtpExpiryTime` = p_OtpExpiryTime
    WHERE `Id` = p_Id;
END $$
DELIMITER ;

-- 5. Verify User OTP
DROP PROCEDURE IF EXISTS `sp_VerifyUserOtp`;
DELIMITER $$
CREATE PROCEDURE `sp_VerifyUserOtp`(
    IN p_Id INT,
    IN p_SecurityStamp VARCHAR(100)
)
BEGIN
    UPDATE `Users`
    SET `IsVerify` = 1,
        `OtpCode` = NULL,
        `OtpExpiryTime` = NULL,
        `SecurityStamp` = p_SecurityStamp
    WHERE `Id` = p_Id;
END $$
DELIMITER ;

-- 6. Update SecurityStamp (On Login)
DROP PROCEDURE IF EXISTS `sp_UpdateSecurityStamp`;
DELIMITER $$
CREATE PROCEDURE `sp_UpdateSecurityStamp`(
    IN p_Id INT,
    IN p_SecurityStamp VARCHAR(100)
)
BEGIN
    UPDATE `Users`
    SET `SecurityStamp` = p_SecurityStamp
    WHERE `Id` = p_Id;
END $$
DELIMITER ;

-- 7. Get User By Id (For SecurityStamp check in Program.cs)
DROP PROCEDURE IF EXISTS `sp_GetUserById`;
DELIMITER $$
CREATE PROCEDURE `sp_GetUserById`(
    IN p_Id INT
)
BEGIN
    SELECT * FROM `Users` WHERE `Id` = p_Id LIMIT 1;
END $$
DELIMITER ;

-- 8. Send OTP to Verified User (For Password Reset)
DROP PROCEDURE IF EXISTS `sp_UpdateVerifiedUserOtp`;
DELIMITER $$
CREATE PROCEDURE `sp_UpdateVerifiedUserOtp`(
    IN p_Id INT,
    IN p_OtpCode VARCHAR(10),
    IN p_OtpExpiryTime DATETIME
)
BEGIN
    UPDATE `Users`
    SET `OtpCode` = p_OtpCode,
        `OtpExpiryTime` = p_OtpExpiryTime
    WHERE `Id` = p_Id;
END $$
DELIMITER ;

-- 9. Verify Reset User OTP
DROP PROCEDURE IF EXISTS `sp_VerifyUserResetOtp`;
DELIMITER $$
CREATE PROCEDURE `sp_VerifyUserResetOtp`(
    IN p_Id INT
)
BEGIN
    UPDATE `Users`
    SET `IsVerify` = 1,
        `OtpCode` = NULL,
        `OtpExpiryTime` = NULL
    WHERE `Id` = p_Id;
END $$
DELIMITER ;

-- 10. Update User Password (After Reset OTP Verification)
DROP PROCEDURE IF EXISTS `sp_UpdateUserPassword`;
DELIMITER $$
CREATE PROCEDURE `sp_UpdateUserPassword`(
    IN p_Id INT,
    IN p_PasswordHash VARCHAR(255)
)
BEGIN
    UPDATE `Users`
    SET `PasswordHash` = p_PasswordHash
    WHERE `Id` = p_Id;
END $$
DELIMITER ;