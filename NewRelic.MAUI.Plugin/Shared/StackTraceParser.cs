/*
 * Copyright (c) 2023-present New Relic Corporation. All rights reserved.
 * SPDX-License-Identifier: Apache-2.0 
 */

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text.RegularExpressions;
using NewRelic.MAUI.Plugin;

namespace NewRelic.MAUI.Plugin
{
    internal static class StackTraceParser
    {
        public static IEnumerable<NativeStackFrame> Parse(Exception exception)
        {
            var stackFrames = new List<NativeStackFrame>();

            ParseLocal(exception, stackFrames);

            return stackFrames;

            static void ParseLocal(Exception exception, List<NativeStackFrame> stackFrames)
            {
                if (exception == null) return;

                stackFrames.AddRange(Parse(exception));

                if (exception is AggregateException aggregateException)
                {
                    var number = 0;
                    foreach (var innerException in aggregateException.InnerExceptions)
                    {
                        var (namespaceName, className) = GetNamespaceNameAndClassName(innerException.GetType());

                        var methodName = string.Empty;

                        if (!string.IsNullOrEmpty(namespaceName))
                        {
                            methodName = $"{className}: {innerException.Message}";
                            className = $"(Inner Exception #{number++}) {namespaceName}";
                        }
                        else
                        {
                            className = $"(Inner Exception #{number++}) {className}: {innerException.Message}";
                        }

                        stackFrames.Add(new NativeStackFrame(className, methodName, "", 0));

                        ParseLocal(innerException, stackFrames);
                    }
                }
                else if (exception.InnerException != null)
                {
                    var (namespaceName, className) = GetNamespaceNameAndClassName(exception.InnerException.GetType());

                    var methodName = string.Empty;

                    if (!string.IsNullOrEmpty(namespaceName))
                    {
                        methodName = $"{className}: {exception.InnerException.Message}";
                        className = $"(Inner Exception) {namespaceName}";
                    }
                    else
                    {
                        className = $"(Inner Exception) {className}: {exception.InnerException.Message}";
                    }

                    stackFrames.Add(new NativeStackFrame(className, methodName, "", 0));

                    ParseLocal(exception.InnerException, stackFrames);
                }
            }
        }

        private static (string? NamespaceName, string ClassName) GetNamespaceNameAndClassName(Type type)
        {
            var className = type.ToString();
            var namespaceName = type.Namespace;

            if (!string.IsNullOrEmpty(namespaceName))
            {
                className = className.Substring(namespaceName.Length + 1);
            }

            return (namespaceName, className);
        }

        public static IEnumerable<NativeStackFrame> ParseException(Exception ex)
        {
            if (ex == null) yield break;

            System.Diagnostics.StackTrace stackTrace = new System.Diagnostics.StackTrace(ex, true);
            foreach (var frame in stackTrace.GetFrames() ?? Array.Empty<StackFrame>())
            {
                var method = frame.GetMethod();
                if (method == null) continue;

                var className = method.DeclaringType?.FullName ?? "<unknown class>";
                var methodName = method.Name;
                var fileName = frame.GetFileName() ?? "<unknown file>";
                var lineNumber = frame.GetFileLineNumber();

                yield return new NativeStackFrame(className, methodName, fileName, lineNumber);
            }
        }
    }
}