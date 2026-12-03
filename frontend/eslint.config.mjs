
import angular from 'angular-eslint';

export default [
  ...angular.configs.tsRecommended.map((config) => ({
    ...config,
    files: ['**/*.ts'],
  })),
  {
    files: ['**/*.ts'],
    processor: angular.processInlineTemplates,
  },
  ...angular.configs.templateRecommended.map((config) => ({
    ...config,
    files: ['**/*.html'],
  })),
  {
    files: ['**/*.html'],
    rules: Object.assign({}, ...angular.configs.templateAccessibility.map((config) =>
      Object.fromEntries(Object.entries(config.rules ?? {}).map(([rule, setting]) =>
        [rule, Array.isArray(setting) ? ['error', ...setting.slice(1)] : 'error'])))),
  },
];
