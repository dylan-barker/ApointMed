# Request handling: in-house handlers

- Use small in-house request handler interfaces rather than MediatR, to keep the stack free of commercial licensing and unnecessary abstraction.
- Each vertical slice owns its request, response, handler, validator and endpoint.
