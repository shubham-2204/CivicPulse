// @ts-check
const eslint = require('@eslint/js');
const tseslint = require('typescript-eslint');
const angular = require('angular-eslint');

const FEATURES = [
  'account',
  'admin',
  'auth',
  'community',
  'complaints',
  'errors',
  'insights',
  'officer',
  'public',
  'reporting',
];

const featureBoundaryConfigs = FEATURES.map((feature) => ({
  files: [`src/app/features/${feature}/**/*.ts`],
  rules: {
    'no-restricted-imports': [
      'error',
      {
        patterns: FEATURES.filter((other) => other !== feature).map((other) => ({
          group: [`../${other}`, `../${other}/*`, `../${other}/**`],
          message: 'Feature modules must not import other features.',
        })),
      },
    ],
  },
}));

module.exports = tseslint.config(
  {
    files: ['**/*.ts'],
    extends: [
      eslint.configs.recommended,
      ...tseslint.configs.recommended,
      ...tseslint.configs.stylistic,
      ...angular.configs.tsRecommended,
    ],
    processor: angular.processInlineTemplates,
    rules: {
      '@typescript-eslint/no-explicit-any': 'error',
      '@angular-eslint/directive-selector': [
        'error',
        { type: 'attribute', prefix: 'app', style: 'camelCase' },
      ],
      '@angular-eslint/component-selector': [
        'error',
        { type: 'element', prefix: ['app', 'cp'], style: 'kebab-case' },
      ],
      'no-restricted-syntax': [
        'error',
        {
          selector: "CallExpression[callee.property.name='bypassSecurityTrustHtml']",
          message: 'bypassSecurityTrustHtml is forbidden (TRD 7.10 / NFR-SEC).',
        },
        {
          selector: "CallExpression[callee.property.name='bypassSecurityTrustScript']",
          message: 'bypassSecurityTrustScript is forbidden (TRD 7.10 / NFR-SEC).',
        },
        {
          selector: "CallExpression[callee.property.name='bypassSecurityTrustStyle']",
          message: 'bypassSecurityTrustStyle is forbidden (TRD 7.10 / NFR-SEC).',
        },
        {
          selector: "CallExpression[callee.property.name='bypassSecurityTrustUrl']",
          message: 'bypassSecurityTrustUrl is forbidden (TRD 7.10 / NFR-SEC).',
        },
        {
          selector: "CallExpression[callee.property.name='bypassSecurityTrustResourceUrl']",
          message: 'bypassSecurityTrustResourceUrl is forbidden (TRD 7.10 / NFR-SEC).',
        },
      ],
    },
  },
  {
    files: ['**/*.html'],
    extends: [...angular.configs.templateRecommended, ...angular.configs.templateAccessibility],
    rules: {
      // angular-eslint has no-outerhtml; [innerHTML] is banned via AST below (CLN-55).
      '@angular-eslint/template/no-outerhtml': 'error',
      'no-restricted-syntax': [
        'error',
        {
          selector: 'BoundAttribute[name="innerHTML"]',
          message: '[innerHTML] is forbidden (TRD 7.10 / NFR-SEC).',
        },
        {
          selector: 'BoundAttribute[name="outerHTML"]',
          message: '[outerHTML] is forbidden (TRD 7.10 / NFR-SEC).',
        },
      ],
    },
  },
  {
    files: ['src/app/shared/**/*.ts', 'src/app/core/**/*.ts', 'src/app/layout/**/*.ts'],
    rules: {
      'no-restricted-imports': [
        'error',
        {
          patterns: [
            {
              group: ['**/features/**', '../features/**', '../../features/**'],
              message: 'Shared, core, and layout modules must not import features.',
            },
          ],
        },
      ],
    },
  },
  ...featureBoundaryConfigs,
);
