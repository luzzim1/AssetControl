namespace AssetControl.Domain.Exceptions;

public class BusinessException(string message) : Exception(message);

public class ConflictException(string message) : BusinessException(message);

public class NotFoundException(string message = "Registro não encontrado.") : Exception(message);

public class ForbiddenException(string message = "Acesso não permitido.") : Exception(message);
