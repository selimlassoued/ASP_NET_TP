using Microsoft.AspNetCore.Identity;

namespace AspCoreFirstApp.Data;

// Messages d'Identity en français pour le formulaire d'inscription.
public class FrenchIdentityErrorDescriber : IdentityErrorDescriber
{
    private static IdentityError Error(string code, string description) =>
        new() { Code = code, Description = description };

    public override IdentityError DuplicateUserName(string userName) =>
        Error(nameof(DuplicateUserName), "Un compte existe déjà avec cet e-mail.");
    public override IdentityError PasswordTooShort(int length) =>
        Error(nameof(PasswordTooShort), $"Le mot de passe doit contenir au moins {length} caractères.");
    public override IdentityError PasswordRequiresDigit() =>
        Error(nameof(PasswordRequiresDigit), "Le mot de passe doit contenir au moins un chiffre.");
    public override IdentityError PasswordRequiresUpper() =>
        Error(nameof(PasswordRequiresUpper), "Le mot de passe doit contenir au moins une majuscule.");
    public override IdentityError PasswordRequiresLower() =>
        Error(nameof(PasswordRequiresLower), "Le mot de passe doit contenir au moins une minuscule.");
}
