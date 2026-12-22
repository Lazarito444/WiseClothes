// ESLint flat config for the Angular web app.
// Run with: npm.cmd run lint  (any finding is an error; --max-warnings 0
// is also set in the script so warnings can never slip through).
//
// Note: @angular-eslint v22 ships plugin/rule objects only (no bundled
// flat `configs`), so the recommended TS rules come from typescript-eslint
// and the Angular rules are enabled explicitly below.
import angularTsPlugin from "@angular-eslint/eslint-plugin";
import angularTemplatePlugin from "@angular-eslint/eslint-plugin-template";
import angularTemplateParser from "@angular-eslint/template-parser";
import jsdoc from "eslint-plugin-jsdoc";
import tseslint from "typescript-eslint";

export default tseslint.config(
  {
    // Generated code is do-not-edit output (contract codegen), never linted.
    ignores: ["**/dist/**", "src/app/core/api/generated/**"],
  },
  {
    files: ["**/*.ts"],
    extends: [tseslint.configs.recommended],
    // Lint inline templates (template: `...`) with the template parser.
    processor: angularTemplatePlugin.processors["extract-inline-html"],
    plugins: {
      "@angular-eslint": angularTsPlugin,
      jsdoc,
    },
    rules: {
      // No `var`: always use const/let.
      "no-var": "error",
      // Unused imports/variables/parameters are errors.
      "@typescript-eslint/no-unused-vars": [
        "error",
        {
          args: "all",
          argsIgnorePattern: "^_",
          varsIgnorePattern: "^_",
          caughtErrorsIgnorePattern: "^_",
        },
      ],
      "no-unused-vars": "off",
      // Core Angular conventions (errors, not warnings).
      "@angular-eslint/component-selector": [
        "error",
        { type: "element", prefix: "app", style: "kebab-case" },
      ],
      "@angular-eslint/directive-selector": [
        "error",
        { type: "attribute", prefix: "app", style: "camelCase" },
      ],
      "@angular-eslint/no-input-rename": "error",
      "@angular-eslint/no-output-native": "error",
      "@angular-eslint/no-output-rename": "error",
      "@angular-eslint/use-lifecycle-interface": "error",
      "@angular-eslint/contextual-lifecycle": "error",
      // Documentation required on every non-private declaration:
      // classes, interfaces, type aliases, enums, functions, exported
      // variables, and public/protected methods and properties.
      // Private members (explicit `private` or #-identifiers) are exempt.
      "jsdoc/require-jsdoc": [
        "error",
        {
          contexts: [
            "ClassDeclaration",
            "TSInterfaceDeclaration",
            "TSTypeAliasDeclaration",
            "TSEnumDeclaration",
            "FunctionDeclaration",
            "ExportNamedDeclaration > VariableDeclaration",
            "MethodDefinition[accessibility='public']",
            "MethodDefinition:not([accessibility='private']):not([key.type='PrivateIdentifier'])",
            "PropertyDefinition[accessibility='public']",
            "PropertyDefinition:not([accessibility='private']):not([key.type='PrivateIdentifier'])",
          ],
        },
      ],
    },
  },
  {
    files: ["**/*.html"],
    plugins: {
      "@angular-eslint-template": angularTemplatePlugin,
    },
    languageOptions: {
      parser: angularTemplateParser,
    },
    rules: {
      "@angular-eslint-template/no-negated-async": "error",
    },
  },
);
