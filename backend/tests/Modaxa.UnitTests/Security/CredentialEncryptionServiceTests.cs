using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Modaxa.Infrastructure.Security;
using Xunit;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.UnitTests.Security
{
    public class CredentialEncryptionServiceTests
    {
        private readonly Guid _workspaceId = Guid.NewGuid();
        private readonly Guid _storeId = Guid.NewGuid();

        private readonly CredentialEncryptionService _service =
            new(new EphemeralDataProtectionProvider());

        private const string TestToken = "fake-test-token-123456";

        [Fact]
        public void Encrypt_ShouldNotReturnPlaintext()
        {
            var encrypted = _service.Encrypt(
                _workspaceId, _storeId,
                "AccessToken", TestToken);

            Assert.NotEqual(TestToken, encrypted);
            Assert.DoesNotContain(TestToken, encrypted);
        }

        [Theory]
        [InlineData("AccessToken")]
        [InlineData("RefreshToken")]
        public void Decrypt_ShouldReturnOriginalToken(string field)
        {
            var encrypted = _service.Encrypt(
                _workspaceId, _storeId,
                field, TestToken);

            var decrypted = _service.Decrypt(
                _workspaceId, _storeId,
                field, encrypted);

            Assert.Equal(TestToken, decrypted);
        }

        [Fact]
        public void Encrypt_SameToken_ShouldProduceDifferentCiphertexts()
        {
            var first = _service.Encrypt(
                _workspaceId, _storeId,
                "AccessToken", TestToken);

            var second = _service.Encrypt(
                _workspaceId, _storeId,
                "AccessToken", TestToken);

            Assert.NotEqual(first, second);
        }

        [Fact]
        public void Decrypt_WithDifferentWorkspace_ShouldFail()
        {
            var encrypted = _service.Encrypt(
                _workspaceId, _storeId,
                "AccessToken", TestToken);

            Assert.ThrowsAny<CryptographicException>(() =>
                _service.Decrypt(
                    Guid.NewGuid(), _storeId,
                    "AccessToken", encrypted));
        }

        [Fact]
        public void Decrypt_WithDifferentStore_ShouldFail()
        {
            var encrypted = _service.Encrypt(
                _workspaceId, _storeId,
                "AccessToken", TestToken);

            Assert.ThrowsAny<CryptographicException>(() =>
                _service.Decrypt(
                    _workspaceId, Guid.NewGuid(),
                    "AccessToken", encrypted));
        }

        [Fact]
        public void Decrypt_WithDifferentField_ShouldFail()
        {
            var encrypted = _service.Encrypt(
                _workspaceId, _storeId,
                "AccessToken", TestToken);

            Assert.ThrowsAny<CryptographicException>(() =>
                _service.Decrypt(
                    _workspaceId, _storeId,
                    "RefreshToken", encrypted));
        }

        [Fact]
        public void Decrypt_WithInvalidCiphertext_ShouldFail()
        {
            Assert.ThrowsAny<CryptographicException>(() =>
                _service.Decrypt(
                    _workspaceId, _storeId,
                    "AccessToken", "invalid-ciphertext"));
        }

        [Fact]
        public void Encrypt_WithEmptyWorkspace_ShouldFail()
        {
            Assert.Throws<ArgumentException>(() =>
                _service.Encrypt(
                    Guid.Empty, _storeId,
                    "AccessToken", TestToken));
        }

        [Fact]
        public void Encrypt_WithEmptyStore_ShouldFail()
        {
            Assert.Throws<ArgumentException>(() =>
                _service.Encrypt(
                    _workspaceId, Guid.Empty,
                    "AccessToken", TestToken));
        }

        [Fact]
        public void Encrypt_WithInvalidField_ShouldFail()
        {
            Assert.Throws<ArgumentException>(() =>
                _service.Encrypt(
                    _workspaceId, _storeId,
                    "InvalidField", TestToken));
        }

        [Fact]
        public void Encrypt_WithEmptyToken_ShouldFail()
        {
            Assert.Throws<ArgumentException>(() =>
                _service.Encrypt(
                    _workspaceId, _storeId,
                    "AccessToken", string.Empty));
        }
    }
}
