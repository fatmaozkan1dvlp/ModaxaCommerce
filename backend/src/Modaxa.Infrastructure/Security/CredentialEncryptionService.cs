using Microsoft.AspNetCore.DataProtection;
using Modaxa.Application.Interfaces.Security;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Infrastructure.Security
{
    public class CredentialEncryptionService
    : ICredentialEncryptionService
    {
        private readonly IDataProtectionProvider _provider;

        public CredentialEncryptionService(
            IDataProtectionProvider provider)
        {
            _provider = provider;
        }

        public string Encrypt(
            Guid workspaceId,
            Guid storeId,
            string fieldName,
            string plaintext)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(plaintext);

            return CreateProtector(
                workspaceId,
                storeId,
                fieldName)
                .Protect(plaintext);
        }

        public string Decrypt(
            Guid workspaceId,
            Guid storeId,
            string fieldName,
            string ciphertext)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(ciphertext);

            return CreateProtector(
                workspaceId,
                storeId,
                fieldName)
                .Unprotect(ciphertext);
        }

        private IDataProtector CreateProtector(
            Guid workspaceId,
            Guid storeId,
            string fieldName)
        {
            if (workspaceId == Guid.Empty)
            {
                throw new ArgumentException(
                    "Workspace ID cannot be empty.",
                    nameof(workspaceId));
            }

            if (storeId == Guid.Empty)
            {
                throw new ArgumentException(
                    "Store ID cannot be empty.",
                    nameof(storeId));
            }

            if (fieldName != "AccessToken" &&
                fieldName != "RefreshToken")
            {
                throw new ArgumentException(
                    "Invalid credential field.",
                    nameof(fieldName));
            }

            return _provider
                .CreateProtector("ModaxaCommerce.StoreCredentials.v1")
                .CreateProtector(workspaceId.ToString("N"))
                .CreateProtector(storeId.ToString("N"))
                .CreateProtector(fieldName);
        }
    }
}
