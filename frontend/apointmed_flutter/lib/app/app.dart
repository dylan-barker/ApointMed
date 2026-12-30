import 'package:flutter/material.dart';

import 'config/app_config.dart';

class ApointMedApp extends StatelessWidget {
  const ApointMedApp({super.key, required this.config});

  final AppConfig config;

  @override
  Widget build(BuildContext context) {
    return MaterialApp(
      title: 'ApointMed',
      debugShowCheckedModeBanner: false,
      home: const Scaffold(body: Center(child: Text('ApointMed'))),
    );
  }
}
