% Set the folder path
folder_path = pwd; % Use current directory, or specify the path

% Change to the folder containing the data
cd(folder_path);

% Read the data
fid = fopen('stylus_positions_1.vtk', 'r');
line = fgetl(fid);
while ~contains(line, 'POINTS')
    line = fgetl(fid);
end

% Now read the numeric data
data = fscanf(fid, '%f %f %f', [3, Inf])';
fclose(fid);

% Extract x, y, and z coordinates and convert to mm
x = data(:, 1) * 1000;
y = data(:, 2) * 1000;
z = data(:, 3) * 1000;

% Perform k-means clustering
k = 9; % Number of locations
[idx, centroids] = kmeans([x, y, z], k);

% Analyze each cluster
cluster_stats = struct();

for i = 1:k
    cluster_points = [x(idx==i), y(idx==i), z(idx==i)];
    cluster_center = centroids(i, :);
    
    % Calculate distances from each point to the cluster center
    distances = sqrt(sum((cluster_points - cluster_center).^2, 2));
    
    cluster_stats(i).center = cluster_center;
    cluster_stats(i).mean = mean(cluster_points);
    cluster_stats(i).std = std(cluster_points);
    cluster_stats(i).range = range(cluster_points);
    cluster_stats(i).num_points = size(cluster_points, 1);
    cluster_stats(i).mean_distance = mean(distances);
    cluster_stats(i).max_distance = max(distances);
    cluster_stats(i).min_distance = min(distances);
    cluster_stats(i).std_distance = std(distances);
end

% Create a 3D scatter plot of measured points
figure;
scatter3(x, y, z, 10, idx, 'filled');
hold on;
scatter3(centroids(:,1), centroids(:,2), centroids(:,3), 100, 'k', 'filled');
xlabel('X (mm)');
ylabel('Y (mm)');
zlabel('Z (mm)');
title('3D Scatter Plot of Measured Points');
colorbar;

% Add text labels for each centroid
for i = 1:k
    text(centroids(i,1), centroids(i,2), centroids(i,3), sprintf('  %d', i), 'Color', 'k', 'FontWeight', 'bold','FontSize',12);
end

% Set equal axis scaling
axis equal;

% Save the figure
saveas(gcf, 'measurement_scatter_plot.png');

% Display and save results
fid = fopen('measurement_analysis_results.txt', 'w');

% Output centroids and their order
disp('Cluster Centroids (in mm):');
for i = 1:k
    fprintf('Cluster %d: (%.3f, %.3f, %.3f)\n', i, centroids(i,1), centroids(i,2), centroids(i,3));
    fprintf(fid, 'Cluster %d: (%.3f, %.3f, %.3f)\n', i, centroids(i,1), centroids(i,2), centroids(i,3));
end
fprintf('\n');
fprintf(fid, '\n');

for i = 1:k
    fprintf('Cluster %d:\n', i);
    fprintf('Center (mm): (%.3f, %.3f, %.3f)\n', cluster_stats(i).center);
    fprintf('Number of points: %d\n', cluster_stats(i).num_points);
    fprintf('Mean distance to center (mm): %.3f\n', cluster_stats(i).mean_distance);
    fprintf('Max distance to center (mm): %.3f\n', cluster_stats(i).max_distance);
    fprintf('Min distance to center (mm): %.3f\n', cluster_stats(i).min_distance);
    fprintf('Std dev of distances (mm): %.3f\n', cluster_stats(i).std_distance);
    fprintf('Std dev of coordinates (mm): (%.3f, %.3f, %.3f)\n', cluster_stats(i).std);
    fprintf('\n');
    
    % Write to file
    fprintf(fid, 'Cluster %d:\n', i);
    fprintf(fid, 'Center (mm): (%.3f, %.3f, %.3f)\n', cluster_stats(i).center);
    fprintf(fid, 'Number of points: %d\n', cluster_stats(i).num_points);
    fprintf(fid, 'Mean distance to center (mm): %.3f\n', cluster_stats(i).mean_distance);
    fprintf(fid, 'Max distance to center (mm): %.3f\n', cluster_stats(i).max_distance);
    fprintf(fid, 'Min distance to center (mm): %.3f\n', cluster_stats(i).min_distance);
    fprintf(fid, 'Std dev of distances (mm): %.3f\n', cluster_stats(i).std_distance);
    fprintf(fid, 'Std dev of coordinates (mm): (%.3f, %.3f, %.3f)\n', cluster_stats(i).std);
    fprintf(fid, '\n');
end

% Calculate overall statistics
overall_mean_distance = mean([cluster_stats.mean_distance]);
overall_max_distance = max([cluster_stats.max_distance]);
overall_std_distance = mean([cluster_stats.std_distance]);

fprintf('Overall Statistics:\n');
fprintf('Mean distance to cluster centers (mm): %.3f\n', overall_mean_distance);
fprintf('Max distance to any cluster center (mm): %.3f\n', overall_max_distance);
fprintf('Average std dev of distances (mm): %.3f\n', overall_std_distance);

% Append overall statistics to file
fprintf(fid, 'Overall Statistics:\n');
fprintf(fid, 'Mean distance to cluster centers (mm): %.3f\n', overall_mean_distance);
fprintf(fid, 'Max distance to any cluster center (mm): %.3f\n', overall_max_distance);
fprintf(fid, 'Average std dev of distances (mm): %.3f\n', overall_std_distance);
fclose(fid);

disp('Analysis complete. Results saved to measurement_analysis_results.txt');