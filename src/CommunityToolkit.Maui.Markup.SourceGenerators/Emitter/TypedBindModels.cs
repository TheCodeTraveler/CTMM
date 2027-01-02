namespace CommunityToolkit.Maui.Markup.SourceGenerators;

// Pipeline values: no symbol or syntax node, so that an unchanged call is equal to its earlier model

// An [UnsafeAccessor] for a member that only its own class can read, declared with the type parameters of the member's type
sealed record MemberAccessorModel(string TypeParameters, string Constraints, string OwnerType, string MemberType, string MetadataName, bool IsField);

sealed record MemberReadModel(string Name, MemberAccessorModel? Accessor, string TypeArguments, string? CastType);

// Without Reads, only IsSetterAccessible is passed on. That names no type, so it works for every view model.
sealed record GetterModel(string ContextType, string SourceType, EquatableArray<MemberReadModel> Reads, bool IsSetterAccessible);

sealed record InterceptorParameterModel(string Type, string Name, GetterModel? Getter);

sealed record InterceptorModel(string ReturnType, string MethodName, string TypeParameters, string Constraints, string InterceptedMethod, EquatableArray<InterceptorParameterModel> Parameters);

sealed record TypedBindCallModel(string FilePath, string InterceptsLocation, InterceptorModel Interceptor);

// AlwaysGenerated also has the interceptors that no call uses
sealed record TypedBindFileModel(string HintName, EquatableArray<InterceptorModel> AlwaysGenerated, EquatableArray<TypedBindCallModel> Calls);