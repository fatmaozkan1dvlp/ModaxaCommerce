using Microsoft.AspNetCore.DataProtection;
using Modaxa.Infrastructure.Security;
using Xunit;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.UnitTests.Security
{
    public class CredentialPersistenceTests
    {
        [Fact]
        public void Token_ShouldBeDecryptable_AfterProviderRecreation()
        {
            var directory = new DirectoryInfo(
                Path.Combine(
                    Path.GetTempPath(),
                    "ModaxaCredentialTests",
                    Guid.NewGuid().ToString("N")));

            directory.Create();

            try
            {
                var workspaceId = Guid.NewGuid();
                var storeId = Guid.NewGuid();

                const string token = "fake-persistence-test-token";

                var firstProvider = CreateProvider(directory);

                var firstService =
                    new CredentialEncryptionService(firstProvider);

                var encrypted = firstService.Encrypt(
                    workspaceId,
                    storeId,
                    "AccessToken",
                    token);

                var secondProvider = CreateProvider(directory);

                var secondService =
                    new CredentialEncryptionService(secondProvider);

                var decrypted = secondService.Decrypt(
                    workspaceId,
                    storeId,
                    "AccessToken",
                    encrypted);

                Assert.Equal(token, decrypted);
            }
            finally
            {
                directory.Delete(recursive: true);
            }
        }

        private static IDataProtectionProvider CreateProvider(
            DirectoryInfo directory)
        {
            return DataProtectionProvider.Create(
                directory,
                builder =>
                {
                    builder.SetApplicationName(
                        "ModaxaCommerce.Tests");

                    if (OperatingSystem.IsWindows())
                    {
                        builder.ProtectKeysWithDpapi();
                    }
                });
        }
    }
}
