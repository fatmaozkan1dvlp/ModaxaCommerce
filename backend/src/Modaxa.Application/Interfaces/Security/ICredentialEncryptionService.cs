using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.Interfaces.Security
{
    public interface ICredentialEncryptionService
    {
        string Encrypt(
            Guid workspaceId,
            Guid storeId,
            string fieldName,
            string plaintext);

        string Decrypt(
            Guid workspaceId,
            Guid storeId,
            string fieldName,
            string ciphertext);
    }
}
