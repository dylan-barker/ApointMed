import 'package:dio/dio.dart';

import '../errors/api_exception.dart';

/// Thin wrapper around [Dio] that maps every failure to [ApiException].
class ApiClient {
  ApiClient(this._dio);

  final Dio _dio;

  Dio get dio => _dio;

  Future<T> get<T>(
    String path, {
    Map<String, dynamic>? queryParameters,
    Map<String, Object?>? headers,
    CancelToken? cancelToken,
    required T Function(dynamic data) decoder,
  }) {
    return _send(
      () => _dio.get<dynamic>(
        path,
        queryParameters: queryParameters,
        options: headers == null ? null : Options(headers: headers),
        cancelToken: cancelToken,
      ),
      decoder,
    );
  }

  Future<T> post<T>(
    String path, {
    Object? data,
    Map<String, Object?>? headers,
    CancelToken? cancelToken,
    required T Function(dynamic data) decoder,
  }) {
    return _send(
      () => _dio.post<dynamic>(
        path,
        data: data,
        options: headers == null ? null : Options(headers: headers),
        cancelToken: cancelToken,
      ),
      decoder,
    );
  }

  Future<T> put<T>(
    String path, {
    Object? data,
    Map<String, Object?>? headers,
    CancelToken? cancelToken,
    required T Function(dynamic data) decoder,
  }) {
    return _send(
      () => _dio.put<dynamic>(
        path,
        data: data,
        options: headers == null ? null : Options(headers: headers),
        cancelToken: cancelToken,
      ),
      decoder,
    );
  }

  Future<T> delete<T>(
    String path, {
    Object? data,
    Map<String, dynamic>? queryParameters,
    CancelToken? cancelToken,
    required T Function(dynamic data) decoder,
  }) {
    return _send(
      () => _dio.delete<dynamic>(
        path,
        data: data,
        queryParameters: queryParameters,
        cancelToken: cancelToken,
      ),
      decoder,
    );
  }

  Future<T> _send<T>(
    Future<Response<dynamic>> Function() call,
    T Function(dynamic data) decoder,
  ) async {
    try {
      final response = await call();
      return decoder(response.data);
    } on DioException catch (error) {
      throw ApiException.fromDioException(error);
    }
  }
}
