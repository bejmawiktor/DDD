namespace DDD.Tests.Unit.Domain.Rules.TestDoubles;

internal record CreationContextFake(string TextField, int IntField);

internal record TextFieldUpdateContextFake(string TextField);

internal record EntityOperationContextFake(int Amount);
